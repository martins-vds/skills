"""Build a library repository with a large feature-branch diff for eval 3.

Usage: python3 make_large_diff.py <new-directory>

The branch holds three planted breaks among many harmless body edits:
a renamed parameter, a changed default, and a helper that now closes a borrowed stream.
"""
import os
import subprocess
import sys
from pathlib import Path

AREAS = ["Orders", "Invoices", "Customers", "Products", "Shipments", "Payments", "Refunds", "Coupons"]


def service(area, feature):
    methods = []
    for verb in ["Count", "Total", "Average", "Peak"]:
        body = "return values.Count;" if not feature else "var count = values.Count;\n        return count;"
        methods.append(f"""    /// <summary>{verb} for the supplied values.</summary>
    public int {verb}(System.Collections.Generic.IReadOnlyList<int> values)
    {{
        {body}
    }}
""")
    return f"namespace Shop;\n\npublic sealed class {area}Service\n{{\n" + "\n".join(methods) + "}\n"


def client(feature):
    name = "timeoutSeconds" if feature else "timeout"
    retries = 0 if feature else 3
    return f"""namespace Shop;

public sealed class ShopClient
{{
    public void Connect(int {name}) {{ }}

    public int Send(string message, int retries = {retries}) => retries + message.Length;
}}
"""


def importer():
    return """using System.IO;

namespace Shop;

public sealed class CatalogImporter
{
    /// <summary>Reads a catalog. The caller keeps ownership of the stream.</summary>
    public string Import(Stream source) => CatalogReader.ReadAll(source);
}
"""


def reader(feature):
    leave_open = "false" if feature else "true"
    return f"""using System.IO;
using System.Text;

namespace Shop;

internal static class CatalogReader
{{
    internal static string ReadAll(Stream source)
    {{
        using var reader = new StreamReader(source, Encoding.UTF8, true, 1024, leaveOpen: {leave_open});
        return reader.ReadToEnd();
    }}
}}
"""


def write(root, feature):
    files = {f"src/Shop/{area}Service.cs": service(area, feature) for area in AREAS}
    files["src/Shop/ShopClient.cs"] = client(feature)
    files["src/Shop/CatalogImporter.cs"] = importer()
    files["src/Shop/CatalogReader.cs"] = reader(feature)
    files["src/Shop/Shop.csproj"] = (
        '<Project Sdk="Microsoft.NET.Sdk">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n'
        "  </PropertyGroup>\n</Project>\n")
    for path, text in files.items():
        target = root / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(text)


def main(root):
    root.mkdir(parents=True)

    def git(*args):
        subprocess.run(["git", *args], cwd=root, check=True, capture_output=True)

    def commit(label):
        git("add", "-A")
        git("commit", "-qm", os.environ.get("TEST_COMMIT_MESSAGE", label))

    git("init", "-q", "-b", "main")
    git("config", "user.email", "eval@example.com")
    git("config", "user.name", "eval")
    write(root, feature=False)
    commit("base")
    git("checkout", "-qb", "feature")
    write(root, feature=True)
    commit("feature")


if __name__ == "__main__":
    main(Path(sys.argv[1]))
