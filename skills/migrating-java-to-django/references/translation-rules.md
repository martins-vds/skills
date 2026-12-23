# Java → Python / Django Translation Rules

This is the **fixed component** of the transformation contract (methodology §2). Apply Part A to
every transformation; apply Part B when a Java construct maps onto a Django framework concept;
delegate Part C to the dedicated database skills.

The article produced *plain* Python. Parts B and C are this skill's additions for a real Django
application backed by PostgreSQL.

---

## Part A — Language-level rules (article §3.3)

Deterministic. Applied uniformly so output is consistent and idiomatic.

### Naming
- `snake_case` — functions, methods, variables, module names.
- `PascalCase` — classes.
- `UPPER_SNAKE_CASE` — constants.

### Collections
| Java                   | Python                                            |
| ---------------------- | ------------------------------------------------- |
| `ArrayList` / `List`   | `list`                                            |
| `HashMap` / `Map`      | `dict`                                            |
| `LinkedList` / `Deque` | `collections.deque`                               |
| `HashSet` / `Set`      | `set`                                             |
| `TreeMap` / `TreeSet`  | sorted `dict`/`set`, or `sortedcontainers`        |
| `T[]` (array)          | `list` (or `array`/`numpy` for numeric hot paths) |
| `Optional<T>`          | `T \| None` + explicit `None` checks              |

### Numbers & precision
| Java                              | Python                                                         |
| --------------------------------- | -------------------------------------------------------------- |
| `int` / `long` / `short` / `byte` | `int` (Python ints are unbounded — see overflow hotspot)       |
| `double` / `float`                | `float`                                                        |
| `BigInteger`                      | `int`                                                          |
| `BigDecimal`                      | `decimal.Decimal` — **never `float`**; preserve scale/rounding |

For money and any exact arithmetic use `Decimal`, and map Oracle `NUMBER(p,s)` to
`DecimalField(max_digits=p, decimal_places=s)`. Java fixed-width integer overflow has no Python
equivalent — flag it per the validation-metrics hotspots and test it explicitly.

### Exceptions
| Java                             | Python                                   |
| -------------------------------- | ---------------------------------------- |
| `IllegalArgumentException`       | `ValueError`                             |
| `NullPointerException`           | `AttributeError` / explicit `None` check |
| `ArrayIndexOutOfBoundsException` | `IndexError`                             |
| `IllegalStateException`          | `RuntimeError`                           |
| `NumberFormatException`          | `ValueError`                             |
| `IOException`                    | `OSError`                                |
| `UnsupportedOperationException`  | `NotImplementedError`                    |

### I/O
- `System.out.println(...)` → `print(...)`
- `System.err.println(...)` → `print(..., file=sys.stderr)`
- `Logger`/`slf4j` calls → `logging` module / Django logging config.

### Accessors
- Delete `getX()` / `setX()` pairs → use direct attribute access.
- Use `@property` **only** when the accessor computes or validates something.

### Formatting
- String concatenation and `String.format(...)` / `StringBuilder` → f-strings.

### Type hints
- Add PEP 484 annotations where they improve clarity: public method signatures, service
  boundaries, model field types. Don't annotate trivial locals.

### Output purity
- A generated module is **valid Python only** — no leftover Java comments as noise, no markdown
  fences, no half-translated stubs. If a unit cannot be fully translated, stop and flag it
  (self-monitoring), don't emit a broken file.

---

## Part B — Framework mapping (Java/Spring/JEE → Django)

The migration-specific layer. Use the `django-patterns` skill for the canonical project layout
and `django-security` for the auth/permissions mapping.

| Java / Spring / JEE                            | Django equivalent                                                          |
| ---------------------------------------------- | -------------------------------------------------------------------------- |
| JPA/Hibernate `@Entity`                        | `models.Model` subclass                                                    |
| `@Id`, `@GeneratedValue`                       | implicit `pk` / `AutoField` / `BigAutoField`                               |
| `@Column(...)`                                 | model field (`CharField`, `IntegerField`, `DecimalField`, …)               |
| `@OneToMany` / `@ManyToOne`                    | `ForeignKey` + related managers                                            |
| `@ManyToMany`                                  | `ManyToManyField`                                                          |
| `@OneToOne`                                    | `OneToOneField`                                                            |
| Repository / DAO / `EntityManager`             | model `Manager` + `QuerySet` methods                                       |
| `@Service` business logic                      | `services.py` functions/classes (thin views, fat services/models)          |
| `@RestController` / `@Controller`              | DRF `ViewSet`/`APIView`, or Django views                                   |
| `@RequestMapping` / `@GetMapping` etc.         | `urls.py` routes + view methods                                            |
| DTO / request & response beans                 | DRF `Serializer` classes                                                   |
| Bean Validation (`@NotNull`, `@Size`, …)       | serializer/model validators                                                |
| `application.properties` / XML config          | `config/settings/*.py`                                                     |
| Spring profiles (dev/prod)                     | settings split: `base.py` / `development.py` / `production.py` / `test.py` |
| Maven/Gradle dependencies                      | `requirements/*.txt` or `pyproject.toml`                                   |
| JUnit / Mockito                                | pytest-django / `factory_boy` / `unittest.mock`                            |
| Filters / Interceptors                         | Django middleware                                                          |
| `@Scheduled` / Quartz jobs                     | Celery + beat (use the `django-celery` skill)                              |
| Servlets                                       | Django views                                                               |
| JSP / Thymeleaf / FreeMarker                   | Django templates                                                           |
| `@Transactional`                               | `transaction.atomic()`                                                     |
| JDBC / raw Oracle SQL                          | Django ORM + PostgreSQL (Part C)                                           |
| MyBatis / iBatis mapper XML (hand-written SQL) | ORM queries where expressible; otherwise reviewed raw SQL                  |

Guidance:
- Prefer the ORM over raw SQL. Keep raw SQL only where a query is too complex to express in the
  ORM, and review it with `postgresql-code-review`.
- **MyBatis/iBatis mappers are the highest-risk artifacts.** Each `<select>`/`<update>` is *both* a
  framework migration *and* an Oracle→PostgreSQL dialect migration, so it is where semantic
  equivalence most often breaks. Treat every statement as its own golden-behavior unit (Gate 2)
  and route its SQL through the Part C database skills.
- Map one Java package/bounded-context to one Django app where boundaries align; consult the
  `architecture-patterns` skill when the source uses clean/hexagonal/layered architecture.

---

## Part C — Database (Oracle → PostgreSQL)

**Do not hand-roll database migration.** Delegate to the dedicated skills:

| Need                                              | Skill                                                       |
| ------------------------------------------------- | ----------------------------------------------------------- |
| Risk assessment + post-migration validation       | `reviewing-oracle-to-postgres-migration`                    |
| Stored procedures / functions (PL/SQL → PL/pgSQL) | `migrating-oracle-to-postgres-stored-procedures`            |
| Integration-test planning for data-access code    | `planning-oracle-to-postgres-migration-integration-testing` |
| Documenting behavioral-difference defects         | `creating-oracle-to-postgres-migration-bug-report`          |
| Query review + performance                        | `postgresql-code-review`, `postgresql-optimization`         |

Schema-mapping quick reference (verify details with the review skill's `references/`):

| Oracle               | Django model field / PostgreSQL                           |
| -------------------- | --------------------------------------------------------- |
| `NUMBER(p,0)`        | `IntegerField` / `BigIntegerField`                        |
| `NUMBER(p,s)`        | `DecimalField(max_digits=p, decimal_places=s)`            |
| `VARCHAR2(n)`        | `CharField(max_length=n)`                                 |
| `CLOB`               | `TextField`                                               |
| `DATE` / `TIMESTAMP` | `DateTimeField` (mind timezone — Oracle `DATE` has no tz) |
| `SEQUENCE`           | `AutoField` / explicit sequence                           |
| `BLOB`               | `BinaryField` / file storage                              |

For an existing schema, `python manage.py inspectdb` bootstraps models; then refine field types,
relations, and `Meta` by hand. Watch the article §6.4 and review-skill hotspots: **empty-string
vs NULL**, **collation/`COLLATE "C"` sort order**, type-coercion strictness, and refcursors.
