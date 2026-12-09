# ![Finbuckle Logo](https://www.finbuckle.com/images/finbuckle-32x32-gh.png) MultiTenant <span class="_version">11.0.2</span>

MultiTenant is an open source multi-tenancy library for modern .NET created and maintained by [Finbuckle LLC](https://www.finbuckle.com).
It enables tenant resolution, per-tenant app behavior, and per-tenant data isolation.

See [https://www.finbuckle.com/Products](https://www.finbuckle.com/Products) for more details and documentation.

**This release supports .NET 11.**

Beginning with MultiTenant v10, major version releases align with .NET major version releases.

New development focuses on the latest MultiTenant release version while critical security and severe bug
fixes will be released for prior versions which target .NET versions supported by Microsoft.

In general, you should target the version of MultiTenant that matches your .NET version.

## Open Source Support

Table of Contents

1. [What's New in v<span class="_version">11.0.2</span>](#whats-new)
2. [Open Source Support](#open-source-support)
3. [Quick Start](#quick-start)
4. [Documentation](#documentation)
5. [Sample Projects](#sample-projects)
6. [Build and Test Status](#build-and-test-status)
7. [License](#license)
8. [.NET Foundation](#net-foundation)
9. [Code of Conduct](#code-of-conduct)
10. [Community](#community)
11. [Building from Source](#building-from-source)
12. [Running Unit Tests](#running-unit-tests)

## <a name="whats-new"></a> What's New in v<span class="_version">11.0.2</span>

> This section only lists release update details specific to v<span class="_version">11.0.2</span>. See
> the [changelog file](CHANGELOG.md) for all release update details.
<!--_release-notes-->
### Bug Fixes

#### efcore

* build AddMultiTenantDbContext options per scope ([#1266](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1266) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([2417194](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/24171947615c95e1bcc5d29067d51505b4b86a3a))
* resolve multi-tenant DbContexts outside an ambient tenant scope ([#1266](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1266) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([93c0172](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/93c01727aee2a1c24f8745e058549f34f0315fb0))

#### finbuckle

* resolve OptionsBuilder per-tenant options outside a scope ([#1266](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1266) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([439c076](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/439c076ea9d47f902dbd0a06c19c14284e0a7eb1))
* resolve per-tenant options outside an ambient tenant scope ([#1266](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1266) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([5b2ed04](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/5b2ed04a2d526678cd917185e94b54687e046184))


### Refactoring

#### finbuckle

* share the scope-aware tenant lookup for per-tenant options ([#1266](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1266) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([5cf0909](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/5cf09096e8dff3e41ed0163c1c9489c90db68fe0))



<!--_release-notes-->

## Open Source Maintenance Fee

**Effective November 10th, 2026**

This project participates in the [Open Source Maintenance Fee](https://opensourcemaintenancefee.org).

The source code is freely available under the terms of the LICENSE. To
support sustainable maintenance, use of the project’s official releases
in revenue-generating activities requires adherence to the
[Open Source Maintenance Fee](./OSMFEULA.txt).

In short: if you use this project as part of generating revenue, the
Maintenance Fee applies. The fee directly supports the people maintaining
the project and helps ensure its long-term health.

To pay the Maintenance Fee, [become a Sponsor](https://github.com/sponsors/finbuckle).
See [pricing](https://www.finbuckle.com/Pricing) for details.

Builds that reference the official packages report `FBMT0001` until the EULA is accepted: an error in Release builds and
a warning in other builds. To accept it, set `<AcceptFinbuckleEULA>true</AcceptFinbuckleEULA>` in your project file or
`Directory.Build.props`.

**Additional support is provided by the following organizations:**

<p><a href="https://www.digitalocean.com/">
  <img src="https://opensource.nyc3.cdn.digitaloceanspaces.com/attribution/assets/SVG/DO_Logo_horizontal_blue.svg" alt="Digital Ocean logo" height="40">
</a></p>

<p><a href="https://www.github.com/">
  <img src="https://github.githubassets.com/assets/GitHub-Logo-ee398b662d42.png" alt="GitHub logo" height="40">
</a></p>

<p><a href="https://www.jetbrains.com/">
  <img src="https://resources.jetbrains.com/storage/products/company/brand/logos/jetbrains.svg" alt="Jetbrains logo" height="40">
</a></p>

## Quick Start

MultiTenant is designed to be easy to use and follows standard .NET conventions as much as possible. See the 
[Getting Started](https://www.finbuckle.com/Docs/GettingStarted) documentation for more details.

## Documentation

The library builds on basic multi-tenant functionality to provide a variety of higher level features. See
the [documentation](https://www.finbuckle.com/Docs) for more details:

* [Per-tenant Options](https://www.finbuckle.com/Docs/Options)
* [Per-tenant Authentication](https://www.finbuckle.com/Docs/Authentication)
* [Entity Framework Core Data Isolation](https://www.finbuckle.com/Docs/EFCore)
* [ASP.NET Core Identity Data Isolation](https://www.finbuckle.com/Docs/Identity)

## Sample Projects

A variety of [sample projects](https://github.com/Finbuckle/Finbuckle.MultiTenant/tree/main/samples) are available in
the repository.

## Build and Test Status

![Build and Test Status](https://github.com/Finbuckle/Finbuckle.MultiTenant/actions/workflows/ci.yml/badge.svg)

## License

MultiTenant is licensed differently depending on how you get it:

- **Source code** is licensed under the [Apache 2.0 license](https://www.apache.org/licenses/LICENSE-2.0). See the
  [LICENSE](LICENSE) file. You can build and use the library from source under those terms.
- **Official NuGet packages** are licensed under the [Open Source Maintenance Fee EULA](OSMFEULA.txt). This is the
  license NuGet shows for the packages, and Visual Studio asks you to accept it when you install them.

See [Open Source Maintenance Fee](#open-source-maintenance-fee) for what the EULA requires.

The official packages and their assemblies have GitHub
[artifact attestations](https://docs.github.com/en/actions/concepts/security/artifact-attestations) that prove they
were built from this repository. See [Verifying Packages](https://www.finbuckle.com/Docs/Introduction#verifying-packages)
for how to check them.

## .NET Foundation

This project is supported by the [.NET Foundation](https://dotnetfoundation.org).

## Code of Conduct

This project has adopted the code of conduct defined by the Contributor Covenant to clarify expected behavior in our
community. For more information see the [.NET Foundation Code of Conduct](https://dotnetfoundation.org/code-of-conduct)
or the [CONTRIBUTING.md](CONTRIBUTING.md) file.

## Community

Check out the [GitHub repository](https://github.com/Finbuckle/Finbuckle.MultiTenant) to ask a question, make a request,
or peruse the code!

## Building from Source

From the command line clone the git repository, `cd` into the new directory, and compile with `dotnet build`.

```bash
git clone https://github.com/Finbuckle/Finbuckle.MultiTenant.git
cd Finbuckle.MultiTenant
dotnet build
```

## Running Unit Tests

Run the unit tests from the command line with `dotnet test` from the solution directory.

```bash
dotnet test
```
