# Third-Party Notices

This file records third-party packages used by ToPdfNet. Package versions are
managed in project files.

## Runtime Dependencies

| Component | Purpose | License | Source |
| --- | --- | --- | --- |
| PDFsharp | Managed PDF generation | MIT | https://github.com/empira/PDFsharp |
| HtmlAgilityPack | Forgiving HTML parsing | MIT | https://github.com/zzzprojects/html-agility-pack |
| Microsoft.Extensions.DependencyInjection.Abstractions | Transitive dependency of PDFsharp | MIT | https://github.com/dotnet/runtime |
| Microsoft.Extensions.Logging.Abstractions | Transitive dependency of PDFsharp | MIT | https://github.com/dotnet/runtime |
| System.Security.Cryptography.Pkcs | Transitive dependency of PDFsharp | MIT | https://github.com/dotnet/runtime |

## Test Dependencies

| Component | Purpose | License | Source |
| --- | --- | --- | --- |
| xUnit | Test framework | Apache-2.0 | https://github.com/xunit/xunit |
| Microsoft.NET.Test.Sdk | Test execution | MIT | https://github.com/microsoft/vstest |
| coverlet.collector | Test coverage collection | MIT | https://github.com/coverlet-coverage/coverlet |
| PdfPig | Managed PDF verification in tests | Apache-2.0 | https://github.com/UglyToad/PdfPig |

## Build Dependencies

| Component | Purpose | License | Source |
| --- | --- | --- | --- |
| Microsoft.SourceLink.GitHub | SourceLink metadata during packing | MIT | https://github.com/dotnet/sourcelink |
| Microsoft.SourceLink.Common | Transitive SourceLink build dependency | MIT | https://github.com/dotnet/sourcelink |
| Microsoft.Build.Tasks.Git | Transitive SourceLink build dependency | MIT | https://github.com/dotnet/sourcelink |
