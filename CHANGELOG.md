## [11.0.3](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v11.0.2...v11.0.3) (2026-12-10)

### Bug Fixes

#### aspnetcore

* reference patched Microsoft.Bcl.Cryptography ([#1273](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1273) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([52d3cc2](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/52d3cc2d4908d846e5ab4e1cf442758d9660d593))

#### finbuckle

* exempt organizations under US$1M from the maintenance fee ([#1272](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1272) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([001d13d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/001d13ddf2c27c1cb68ae7bfce6961e20ccb3f28))


## [11.0.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v11.0.1...v11.0.2) (2026-12-09)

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


## [11.0.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v11.0.0...v11.0.1) (2026-12-09)

### Bug Fixes

#### deps

* update dependencies for main ([#1254](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1254) by [@finbuckle-automation[bot]](https://github.com/finbuckle-automation[bot])) ([9bf0a34](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/9bf0a34759599e88aed6bee0898dd4169bcd0cc4))

#### finbuckle

* report FBMT0001 as an error in Release builds ([9f16697](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/9f166979f4a5d2922e2675535317378af9b8153a))


## [11.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.2.0...v11.0.0) (2026-11-24)

### ⚠ BREAKING CHANGES

#### abstractions

* Replace IMultiTenantContext with ITenantContext and remove IMultiTenantContextAccessor, IMultiTenantContextSetter, and the accessor implementations. Consumers must use the ambient tenant context scope APIs. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* ITenantResolver.ResolveAsync returns tenant information directly and exposes the primary store and cache metadata through the updated resolver contract. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))

#### aspnetcore

* UseMultiTenant<TId>() throws a MultiTenantException at startup unless AddHttpAmbientTenantScope() was called, either directly or by an ASP.NET Core builder helper. Apps that configure only general-purpose methods such as WithStaticStrategy, WithDelegateStrategy or WithStrategy must call AddHttpAmbientTenantScope() themselves. The middleware also throws for a request that has no active ambient tenant scope. ([#1238](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1238) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* A tenant set earlier in the pipeline, for example with HttpContext.SetTenantInfo in middleware before UseMultiTenant, is now kept and tenant resolution is skipped. Previously the middleware began a new scope after resolution and discarded it. ([#1238](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1238) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* ASP.NET Core integrations no longer expose or consume the removed IMultiTenantContext accessor and setter abstractions; inject ITenantContext instead. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))

#### efcore

* Querying a multi-tenant entity type through a context without a tenant set now returns no rows. It previously threw an InvalidOperationException ("An exception was thrown while attempting to evaluate a LINQ query parameter expression") wrapping a NullReferenceException. ([#1239](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1239) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* `IsMultiTenant` on entity types was a method and is now a property. Its receiver is now non-nullable, so callers that pass a nullable entity type (for example the result of `FindEntityType`) get nullable warnings and must check for null first. ([#1239](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1239) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* Multi-tenant DbContext constructors no longer accept IMultiTenantContextAccessor; resolve ITenantContext through the ambient scope. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))

#### efcoreidentity

* Multi-tenant identity DbContext constructors no longer accept IMultiTenantContextAccessor; use ITenantContext from the ambient scope. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))

#### finbuckle

* ITenantScopeProvider has two new members, EndScope() and HasScope. Custom implementations of ITenantScopeProvider must implement them. ([#1238](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1238) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* `ConfigurationStore` creates tenants with `ConfigurationBinder.Get<TTenantInfo>()` from the tenant section layered over `Defaults`, instead of binding both sections onto an uninitialized object. A type with no parameterless constructor must have a single public constructor whose parameters match configuration keys (or use the new factory overload). Collection properties present in both `Defaults` and a tenant section are overlaid by index rather than appended (for example `["a","b"]` in `Defaults` and `["c"]` in a tenant gives `["c","b"]`); dictionary properties are merged by key. Because constructors and property initializers now run, plain properties keep their initializer values when not configured, and collection initializers are added to rather than replaced. ([#1232](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1232) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* Removes the public TypeExtensions.ImplementsOrInheritsUnboundGeneric method. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* Remove accessor and setter registrations in favor of ITenantContext and ITenantScopeProvider. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* IMultiTenantStore methods accept cancellation tokens; RemoveAsync removes by tenant ID and RemoveByIdentifierAsync removes by identifier. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* Replace ITenantResolver.Stores with one primary Store and StoreCaches, and remove DistributedCacheStore and MultiTenantStoreWrapper. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* Remove InMemoryStoreOptions and its configuring overload. Tenant identifiers are case-insensitive and initial tenants are added through TenantManager. ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))

#### general

* Only the net11.0 framework is targeted and runtime async is enabled. ([#1237](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1237) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode))
* `ITenantInfo` is now `ITenantInfo<TId>` where `TId` is any `Equatable<TId>`, e.g. `int` or `GUID`. Other types and methods taking a `TTenantType` generic type parameter now also take a `TId` generic type parameter. ([#1188](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1188) by [@mvanput](https://github.com/mvanput))
* `default(TId)` is treated as tenant not-set similar to how previously `null` was considered not-set. ([#1188](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1188) by [@mvanput](https://github.com/mvanput))


### Features

#### aspnetcore

* require a singleton ITenantScopeProvider at startup ([#1238](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1238) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([512544b](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/512544b38a471a1bc6d619d450573042d50337db))

#### efcore

* validate the tenant id type when the model is built ([#1239](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1239) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([713154a](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/713154af53ef55041c648bef672adeca95519aa4))

#### finbuckle

* require OSMF EULA acceptance for official packages ([#1241](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1241) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([b90a1ff](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b90a1ff61c9990e5d0ef07a78f7d6dae32a73bc5))
* attest NuGet packages and assemblies before publishing ([#1242](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1242) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([e12e081](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/e12e0810cbbf3f0141754845bf8faf6ee9b31b45))
* add RunInTenantScopeAsync to run a delegate as a tenant ([#1238](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1238) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([8c66dd9](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/8c66dd9a1c8664c9f94132fc68942291598e441b))


### Bug Fixes

#### aspnetcore

* begin the ambient tenant scope from a startup filter ([#1240](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1240) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([638b09e](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/638b09e25ed0629b395b74a74603cf216a71889a))

#### finbuckle

* keep decorated services owned by the container ([#1238](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1238) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([4d4e8b5](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/4d4e8b5074763a5f4eaed3a4596a8a483c151ce5))
* key in-memory store lookups by snapshot ids ([#1232](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1232) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([4555318](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/4555318b6770ef407558c47f86e66d1b9f7cdf81))
* propagate cancellation through remote store requests ([#1212](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1212) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([dfd1e67](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/dfd1e67190b3758719b3b98f0f21f47d2f75212a))


## [10.1.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.1.1...v10.1.2) (2026-07-14)

### Bug Fixes

#### aspnetcore

* handle missing remote callback state consistently ([#1177](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1177) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([2775977](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/2775977626cfb911278d41680071a4ac7347d0ae))

#### deps

* update source dependencies ([#1180](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1180) by [@github-actions[bot]](https://github.com/github-actions[bot])) ([c741331](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/c74133184dfe0916bd78d8dab51ba82b5d6d1ce9))

#### finbuckle

* keep in-memory identifier lookup consistent on update ([#1177](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1177) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([15474ff](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/15474ff658632ec4b358030dd23d4068aa29f589))
* improve service decoration for keyed registrations and validation ([#1176](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1176) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([b308761](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b3087614247957377f5fe5b97b91b4508779783e))

#### general

* replace closed per-tenant options registrations ([#1173](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1173) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([4b5ac9f](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/4b5ac9f0b012b33d07753473cdfb39cbd4aad998))
* invalidate named options across tenants ([#1173](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1173) by [@AndrewTriesToCode](https://github.com/AndrewTriesToCode)) ([16dcf33](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/16dcf335437494a359f8b9ab6320e71afc6221e7))


## [10.1.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.1.0...v10.1.1) (2026-06-10)

### Bug Fixes

* Bump the microsoft-packages group with 16 updates ([#1144](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1144)) (([635d350](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/635d3507c27f177a8b22d8f91fb09fa792e248c3)))

## [10.1.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.0.8...v10.1.0) (2026-05-25)

### Features

* add functionality to conditionally bypass middleware in ASP.NET Core ([#1134](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1134)) (([fd2e0f6](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/fd2e0f62c63fe1c69722448eb0b3e7493f02c84b)))

### Bug Fixes

* prevent multiple event handlers being registered for EnforceMultiTenantOnTracking ([#1133](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1133)) (([b179b6e](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b179b6ec5738aba4e6f81e6c99762a9f1ad2f861)))

## [10.0.8](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.0.7...v10.0.8) (2026-05-12)

### Bug Fixes

* Bump the microsoft-packages group with 15 updates ([#1123](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1123)) ([9bc0f99](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/9bc0f9906ebe58dc4d13ab78a01f381c5cedc468))

## [10.0.7](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.0.6...v10.0.7) (2026-04-29)

### Bug Fixes

* update to 10.0.7 for version alignment with .NET ([#1120](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1120)) ([3a470ed](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/3a470ed624844a1ca2dc6607efc456de81bb9026))

## [10.0.6](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.0.5...v10.0.6) (2026-04-21)

### Bug Fixes

* Bump the microsoft-packages group with 15 updates ([#1115](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1115)) ([02a2415](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/02a2415728b702ffd1bff3bd81942605a92f7b04))

## [10.0.5](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.0.4...v10.0.5) (2026-04-15)

### Bug Fixes

* Bump the microsoft-packages group with 15 updates ([#1112](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1112)) ([603ffc0](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/603ffc01538a098221ae4c360d25ef3c49df8150))

## [10.0.4](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.0.3...v10.0.4) (2026-03-12)

### Bug Fixes

* Bump Microsoft.AspNetCore.Authentication.OpenIdConnect and 15 others ([#1104](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1104)) ([bcaf705](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/bcaf7050df1ee8d8ac170a9802e8a0b8f21dd1be))

## [10.0.3](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.0.2...v10.0.3) (2026-02-11)

### Bug Fixes

* add logging level checks to improve perf ([#1095](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1095)) ([78c1cad](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/78c1cad7e1e1659baa704e44bf9289e975cbfebe))
* Bump the microsoft-packages group with 15 updates ([#1098](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1098)) ([1b96122](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/1b96122b89597715ec75d195d304319f443a6109))

## [10.0.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.0.1...v10.0.2) (2026-01-14)

### Bug Fixes

* correct store skip take order bug ([#1076](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1076)) ([42a6139](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/42a6139d05f45ed21700b1c71f70b3a0362c3708))
* re-add ITenantInfo interface ([#1075](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1075)) ([4b4db14](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/4b4db1487f012961671dd7969c94ef143dfc7c17))
* remove the shadow `TenantId` property when calling `IsNotMultiTenant()` ([#1079](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1079)) ([d258b62](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/d258b622600e96da160638a7fee7b53d615a7e0e))
* update dependencies for .NET 10.0.2 ([#1084](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1084)) ([def5e59](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/def5e59d5a577d51b000a7df55c58fef018c1205))

## [10.0.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v10.0.0...v10.0.1) (2025-12-10)

### Bug Fixes

* delegate strategy correctly resolves at runtime with derived types ([#1053](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1053)) ([7fd5559](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/7fd5559baca169e8913f5392bbdea10398e5fea1))
* update dependencies ([#1051](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1051)) ([944ac70](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/944ac704887ea908e2294d89a103c9098f0a9f9b))
* update dependencies ([#1062](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1062)) ([840fbaa](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/840fbaa2fd1d2db158e224076c0b3411e7694159))

## [10.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.4.2...v10.0.0) (2025-11-20)

### ⚠ BREAKING CHANGES

* In prior versions user provided generic types to the `MultiTenantIdentityDbContext` family of classes were not mult-tenant by default. This was confusing and to simplify all are now multi-tenant by default.
* The `RouteStrategy` will include the tenant in the ambient route values used for link generation, similar to `Controller` and `Action`. Can be disabled via the `WithRouteStrategy` overload taking a boolean for `useTenantAmbientRouteValue` set to false.
* General improvements in folder structure to reduce overnesting has caused namespace changes for certain types. Namely some stores and options types.
* BasePathStrategy default behavior is changed to rebase the aspnetcore path base. This was opt in before. Can be set via `BasePathStrategyOptions`.
* This was opt in before. Can be set via `BasePathStrategyOptions`.
* Namespaces were standardized to match folder locations.
* Making TenantInfo a record reduces risk of unintended changes to the current tenant. This change also removes `ITenantInfo` and `TenantInfo` should be used as the base for custom implementations. Note that `EFCoreStore` uses this record as an entity but takes care not to rely on tracking.
* prior extension namespaces were inconsistent, now they are all `{PackageName}.Extensions`, e.g. `Finbuckle.MultiTenant.Options.Extensions`
* Per-tenant options support was previously part of the Finbuckle.MultiTenant package. Projects will need to reference the Finbuckle.MultiTenant.Options package going forward.
* Minor changes to the `IMultiTenantStore` interface signatures.
* Removes the 64 character limit on Tenant ID. This also removes the max length constraint where Tenant ID is used in EF Core if applicable.
* `IMultiTenantContext` and its implementations are now immutable. Changes will require assigning a new instance.
* Prior to this change anonymous filters were used and required special consideration in advanced scenarios. The change to named filters removes these considerations, but named filters cannot be mixed with anonymous filters.
* net8 and net9 targets were removed
* This change better isolates dependencies. Basic interfaces and types are now in the `Finbuckle.MultiTenant.Abstractions` package and `MultiTenantIdentityDbContext` functionality is now in the `Finbuckle.MultiTenant.Identity.EntityFrameworkCore` package.

### Features

* add `IsNotMultiTenant` method to exclude entities from multi-tenancy in EF Core per-tenant data functionality. ([b160826](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b160826d33a41957dddaa664984d1c92124fe97b))
* add Identity passkey multi-tenant support ([7f0bf73](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/7f0bf738107c0ce72d63ffc75a81a88415ab7bec))
* add MultiTenantAmbientValueLinkGenerator to promote tenant route values ([#1041](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1041)) ([259511c](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/259511ca7100d836e17d7ce5dffabe42bb276b81))
* all projects target net10 ([#1007](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1007)) ([1f02e8f](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/1f02e8f9be2a25048b410e312641ef7e2f12cc26))
* BasePathStrategy will rebase the aspnetcore path base by default ([bd7f0d0](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/bd7f0d064f539850309e89041db0ecf9999a87dc))
* BasePathStrategy will rebase the aspnetcore path base by default ([d107d81](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/d107d818ded597ea298108afd1e085b9f241dde8))
* expose many internal types as public and adjust namespaces ([#1030](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1030)) ([f680843](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/f6808434e90b820fe54ff8638085bd2316153a1d))
* Identity entity types are all multi-tenant by default on `MultiTenantIdentityDbContext` variants. ([4e1bd9f](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/4e1bd9faf111344499fcf4feb0eee1636737eef7))
* immutable IMultiTenantContext ([#1018](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1018)) ([03ddeb0](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/03ddeb067654c23e3747f7d2c90b33f7ca0ceeb9))
* improve folder structure ([#1040](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1040)) ([d46ce8c](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/d46ce8c9fb6e6b1cc30c09f6fd4fbb05e076a0bc))
* improved dependency structure with `Finbuckle.MultiTenant.Abstractions` and `Finbuckle.MultiTenant.Identity.EntityFrameworkCore` ([#1006](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1006)) ([e191d83](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/e191d83dfe2b161aeafcf08bcca5978d23bcd783))
* improved store interface ([#1020](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1020)) ([c6a16c4](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/c6a16c44880ac1edcf5b7c09da9986091efe3a52))
* improved xml comments ([#1038](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1038)) ([fdd59b9](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/fdd59b980d9209296d7e4af6a3bb73211e9aa91c))
* improved xml comments ([#1038](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1038)) ([8ee6597](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/8ee65977088989cfb16936fbd70999789cca9d90))
* namespaces for extension methods changed ([#1026](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1026)) ([318fcec](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/318fcecefc53fa765e5d50de730baa8b86be4b95))
* refactors per-tenant options into Finbuckle.MultiTenant.Options package ([#1024](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1024)) ([ca4877f](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/ca4877f2ffccc3d8d686cf449dd865e05db3f6cb))
* removed max char length on TenantInfo ([#1019](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1019)) ([37bb15b](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/37bb15b18c9af505202cc49b221f71654b23ad05))
* TenantInfo is now a record and `ITenantInfo` is removed ([#1029](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1029)) ([21559da](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/21559dab15e20a451aae49252b128bad81549977))
* use named global query filters in EF Core ([#1016](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1016)) ([c3ac833](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/c3ac833a561c6e122d5d618659cf2308c9a0c0c1))

### Bug Fixes

* update dependencies ([#1023](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1023)) ([69ac561](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/69ac5613526acb3e3001bf284698853a3feb9b4e))
* update dependencies ([#1027](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1027)) ([b185944](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b185944a63f3027fed0f04b3aed9eb2491f16959))
* update dependencies ([#1037](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1037)) ([b168900](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b1689005f0ee1437762a7ac511d90931fd2364f1))

### Performance Improvements

* new Lock use ([#1022](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1022)) ([55bde60](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/55bde60fd81c14ca6bdac6d628cd27b3f098f8eb))

### Reverts

* Revert "feat: BasePathStrategy will rebase the aspnetcore path base by default" ([0a154e1](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/0a154e17796ccd09b910ee6b17d1267dbe73ca79))
* Revert "feat: improved xml comments ([#1038](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1038))" ([#1039](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1039)) ([b036339](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b036339eb38430f70d1342afd527f54d9fefc638))
* Revert "feat: refactors per-tenant options into Finbuckle.MultiTenant.Options package ([#1024](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1024))" ([0db79eb](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/0db79ebac593fab6219c6ecf6bfaf82845239558))

## [9.4.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.4.1...v9.4.2) (2025-11-01)

### Bug Fixes

* updated xml code comments and docs ([#1015](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1015)) ([4bfe15d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/4bfe15d1c2e65935831c27525fdcf127a2048622))

## [9.4.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.4.0...v9.4.1) (2025-10-16)

### Bug Fixes

* update dependencies ([#1014](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1014)) ([9bf4cff](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/9bf4cffed88309d0b8e03b62e1423670b97da42f))

## [9.4.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.3.1...v9.4.0) (2025-09-14)

### Features

* added EnforceMultiTenantOnTracking ([#1008](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/1008)) ([6ea8fd3](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/6ea8fd3ff85de36566b53c98d59fe998e821b116))

## [9.3.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.3.0...v9.3.1) (2025-09-10)

### Bug Fixes

* update dependencies ([ad2cca7](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/ad2cca7e8427278a4eb2a36c4f4801e61efa74a6))

## [9.3.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.2.2...v9.3.0) (2025-08-09)

### Features

* Add a RedirectTo Uri to ShortCircuitWhenOptions, enabling the middleware to redirect the user when short circuiting. ([64ad8e2](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/64ad8e2851b670f37f6a7d2b1310e3715484d314))
* Add ExcludeFromMultiTenantResolution() and ExcludeFromMultiTenantResolutionAttribute for endpoints. ([5cd9d3c](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/5cd9d3c37ba85aaaadad231aa1eaf807f6625e26))
* Add ShortCircuitWhen(Action<ShortCircuitWhenOptions> options) and ShortCircuitWhenTenantNotResolved() ([709b0de](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/709b0deda80ce66d8096b53d42b10b83b0bf5297))

### Bug Fixes

* support decorated multiple registered services of same type and fix activator bugs for instance and factory based services ([#994](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/994)) ([0d1b68c](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/0d1b68c135052a206e52e6f2bd68f8b813f5d6b7))
* update dependencies ([#995](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/995)) ([0e0440a](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/0e0440a9391de4be970e3a9648bcac408e841323))

## [9.2.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.2.1...v9.2.2) (2025-07-10)

### Bug Fixes

* update dependencies ([#986](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/986)) ([1455f26](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/1455f2619de4be3ad377f2b9cd8fdacf383fd355))

## [9.2.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.2.0...v9.2.1) (2025-06-18)

### Bug Fixes

* update dependencies ([#982](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/982)) ([d40182a](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/d40182a31d49dd43875e0148259819391c28f5a0))

## [9.2.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.1.4...v9.2.0) (2025-06-03)

### Features

* add Context property to StoreResolveCompletedContext ([#976](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/976)) ([464a55c](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/464a55c2ec490804642ccdfb050941fb6b9d3400))
* add pagination support overload to IMultiTenantStore.GetAllAsync method ([#978](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/978)) ([b8e50a6](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b8e50a65061cc5739fc810ceeefe34617753e43a))
* add more multi-tenant dbcontext factories ([#980](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/980)) ([de67550](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/de67550eb7dae649b30de3fef6fee0b1ba9d5d46))

### Bug Fixes

* remove TenantId from the UserLogin primary key ([#979](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/979)) ([a09fb7b](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/a09fb7b8451bba3164bc13c1009163238d05872d))

## [9.1.4](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.1.3...v9.1.4) (2025-05-14)

### Bug Fixes

* update dependencies ([#974](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/974)) ([dcb8a73](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/dcb8a737b7a52be50a70f35ad6fd08d39ce77601))

## [9.1.3](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.1.2...v9.1.3) (2025-04-09)

### Bug Fixes

* update dependencies ([#966](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/966)) ([eb95530](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/eb95530156f2554cafdb1d29521d724a75787dad))

## [9.1.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.1.1...v9.1.2) (2025-03-20)

### Bug Fixes

* reenable deterministic builds ([#954](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/954)) ([0cd78b3](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/0cd78b3ac917917dd58280733014a7589c05423a))

## [9.1.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.1.0...v9.1.1) (2025-03-18)

### Bug Fixes

* fix cache store leaving orphan tenant on some update scenarios ([#946](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/946)) ([5edd9fe](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/5edd9fee3e59207b67884514322c8f115bf4a543))
* update dependency versions ([#953](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/953)) ([67598c1](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/67598c1489a38e83be1ca0779addb334319d8e7a))

## [9.1.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v9.0.0...v9.1.0) (2025-03-12)

### Features

* add WithDelegateStrategy<TContext, TTenantInfo> ([#932](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/932)) ([a18a935](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/a18a935ea397b4cbd9e52fdcee589212db9d0999))
* add WithHttpContextStrategy ([#934](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/934)) ([e6aeb7c](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/e6aeb7c9c265d39eb4bec0d2be526f582f41f886))
* better async pattern for class libraries ([#942](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/942)) ([8235462](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/82354625d24ced67228246885f9f326389209e9c))
* improved perf for HostStrategy ([#936](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/936)) ([a70f7e0](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/a70f7e0f47eaf180e5f64f1bba61cae59086251a))

### Bug Fixes

* added new analyzers and multiple fixes  ([#937](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/937)) ([9d9b1e4](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/9d9b1e416929ebbd795c0eef3361cca7d6d238ce))
* MultiTenantDbContext.Create should have non nullable TenantInfo ([#916](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/916)) ([9df0527](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/9df0527841549e0dd6e2017cfff3ebc6f03b7e16))

## [9.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v8.0.0...v9.0.0) (2024-11-13)


### ⚠ BREAKING CHANGES

* `OnTenantResolved` and `OnTenantNotResolved` are no longer used. Use the `OnStrategyResolveCompleted`, `OnStoreResolveCompleted`, and `OnTenantResolveCompleted` events instead.
* `MultiTenantDbContext` constructors accepting `ITenantInfo` removed, use `MultiTenantDbContext.Create` factory method instead.
* net6.0 and net7.0 are no longer supported targets.
* dotnet runtime specific dependencies now float to the latest patch version and are locked at release time with a NuGet lock file. This is a security mitigation and may break some builds not on the latest SDKs.

### Features

* add multitenant db factory method ([#894](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/894)) (
  [ea216ff](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/ea216ffb37d241804899ab0f3cd5db1e9c6ae641))
* better tenant resolution events ([#897](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/897)) ([956ca36](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/956ca36670aa8aed38afcbbbdd78f1b79d91287c))
* dotnet 9 support ([#893](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/893)) ([4be1b88](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/4be1b88fb7103223517d2cd8a16ea62c6d6204d5))
* make builds deterministic and set latest GH actions ([#889](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/889)) ([d82f89d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/d82f89da2f7a82bb302aaedfdb5c676cc7051273))

## [8.1.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v8.0.0...v8.1.0) (2025-03-18)

### Bug Fixes

* fix cache store leaving orphan tenant on some update scenarios ([#949](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/949)) ([7929f00](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/7929f00bc2eb8ef82ee01e431bc04ef3b63d6f0f))


### Features

* better async backported ([#951](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/951)) ([a204403](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/a204403666794ea42c850ff5bfb736f1ced30e45))

## [8.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v7.0.2...v8.0.0) (2024-10-12)

### ⚠ BREAKING CHANGES

* This commit brings the release into alignment with the new version policy. See #887 for details.
* Included strategies for ASP.NET Core would throw an exception if the passed context was not an `HttpContext` type. Now they will return null indicating no identifier was found.

### Features

* add GetAllAsync() support for HttpRemoteStore ([#848](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/848)) ([4208149](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/4208149282eaee99e2c02a788a2653faaa24ef7a))
* added the Echo Store. ([#807](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/807)) ([a3e5eee](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/a3e5eee64f0581c5f3d6abca7bb77cc56ef1d75c))
* strategies return null on invalid context type ([#885](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/885)) ([9834575](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/9834575c957fb5bd314cf0970e54a29384026d02))

### Bug Fixes

* BasePathStrategy no longer breaks the strategy chain ([#884](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/884)) ([3263eff](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/3263effae4638656aab827b24094a8e575ae19a0))
* prevent duplicate key annotation in AdjustKey() ([#883](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/883)) ([f75ba2c](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/f75ba2c678079d2e956bf7d32b8e5aee0159e72b))
* removed unused parameter from WithPerTenantRemoteAuthenticationConvention ([#886](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/886)) ([dd17ab5](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/dd17ab51825ec94f4ecfe704f42c6b0457562d98))


## [7.0.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v7.0.1...v7.0.2) (2024-08-03)


### Bug Fixes

* Preserve annotations when adjusting index ([#832](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/832)) ([e765340](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/e765340a3c74268cadf191a55e9a5c082894c2bd))
* strategy wrapper no longer throws on a null context, instead passing it to the actual strategy ([#863](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/863)) ([2b165c7](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/2b165c77db4f82244e33fe1823e865f30b2a3ea2))

## [7.0.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v7.0.0...v7.0.1) (2024-04-28)


### Bug Fixes

* only throw exception in EnforceMultiTenant for null tenant if there are entity changes. ([#819](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/819)) ([ca9e9fd](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/ca9e9fd9a55789d790d31f82756e5ecdac03a28f))

## [7.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.13.1...v7.0.0) (2024-04-21)


### ⚠ BREAKING CHANGES

* (I)MultiTenantContext and (I)TenantInfo are no longer available via dependency injection. Use
  IMultiTenantContextAccessor instead. MultiTenantDbContext and MultiTenantIdentityDbContext will require a new
  constructor that injects IMultiTenantContextAccessor or IMultiTenantContext<TTenantInfo>.
* Many namespaces have been updated for consistency. Most code will only need to use the Finbuckle.MultiTenant or
  Finbuckle.MultiTenant.Abstractions namespace.
* Connection string is removed from ITenantInfo and the default TenantInfo implementation.
* Added support for OptionsBuilder API and more efficient per-tenant options overall.
* WithPerTenantOptions replaced by ConfigurePerTenant service collection extensions methods.
* Unique indexes and the UserLogin primary key in the standard Identity models adjusted to include tenant id.
* IMultiTenantContext nullability reworked and should never be null.

### Features

* better options support ([#681](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/681)) ([1859017](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/185901786f2225eb38b3609770c60b98fdcbc122))
* change default MultiTenantIdentityDbContext default index and key behavior ([81f5612](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/81f5612008c3335192d9b26beb22be9a28beca8b))
* MultiTenantDbContext and MultiTenantIdentityDbContext support for IMultiTenantContextAccessor DI ([9015085](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/901508563af4fa872a0dc3930ff3b8315777b912))
* namespace cleaned up ([b354838](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b354838a90741626c47ea4f109c49f7fe2ca5b3d))
* refactor DI and improve nullability ([eca24bf](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/eca24bfa0c314f95794b235141cff42059cf3fcf))
* remove ConnectionString from ITenantInfo and TenantInfo ([f4e20db](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/f4e20db35fe9e31e1cfb37a667b1ba4b64ce6f3f))


### Bug Fixes

* AdjustKey correctly adding TenantId to primary and foreign keys ([613b4a8](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/613b4a855e919e02910c42f9f534cddba40339c9))

## [6.13.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.13.0...v6.13.1) (2024-01-24)


### Bug Fixes

* update dependency to protect against CVE-2024-21319 ([#781](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/781)) ([c5e0c8a](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/c5e0c8a8e3f60033f97993b7feaf4ff87150a0f8))

## [6.13.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.12.0...v6.13.0) (2023-12-21)


### Features

* .net8.0 LTS release support ([#770](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/770)) ([d7f08f9](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/d7f08f94896b8efa8ca1877bcb0c4920b98ba049))


### Bug Fixes

* OnTenantNotResolved not called correctly ([#729](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/729)) ([a26081c](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/a26081c960786c3eb33f9b2173feed6c33427a74)), closes [#628](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/628)

## [6.12.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.11.1...v6.12.0) (2023-08-25)


### Features

* AdjustIndex preserves existing filter ([#711](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/711)) ([affb66f](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/affb66f268a133916c17c7797138cd16dc67e728))
* net8.0 ([#712](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/712)) ([a137dae](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/a137dae907b2f9b465bee735e9e9eddec64bddf5))

## [6.11.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.11.0...v6.11.1) (2023-07-06)


### Bug Fixes

* make DecorateService public ([#671](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/671)) ([c9746d6](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/c9746d6655f2fa0130031885ebf9b4980a93c531)), closes [#668](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/668)

## [6.11.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.10.0...v6.11.0) (2023-07-01)


### Features

* add HasResolvedTenant to IMultiTenantContext ([#650](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/650)) ([375add5](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/375add51e7317b03652556d4d1d0eb7ef20b8caf))
* perf improvements in BasePathStrategy and  RemoteAuthenticationCallbackStrategy ([#654](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/654)) ([ac1c58a](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/ac1c58aed8ef0f053bfc26adb95078b481c26a58))


### Bug Fixes

* internal refactoring and improved XML comments for intellisense ([c42c53d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/c42c53d6c52bfab340327e40d44060f2bb550010))
* xml docs corrections ([#639](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/639)) ([265d26d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/265d26d338b96813d061cb1b16ed1b575ef48469))

## [6.10.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.9.1...v6.10.0) (2023-01-30)


### Features

* add nongeneric IMultiTenantContext for flexibility ([b3a198f](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/b3a198f46aba9370f3671b62c35ae06b829a7d73))


### Bug Fixes

* fixes undesired context tracking across EFCoreStore methods ([#633](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/633)) ([3605a75](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/3605a75482a4f585dc1115559a40a81eac437154))
* remove netcore3.1 ([#632](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/632)) ([6c21fe9](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/6c21fe999c9d15e50cd0e2fcf480b5d442f7f2f3))

## [6.9.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.9.0...v6.9.1) (2022-11-10)


### Bug Fixes

* update for final .NET 7 release ([#610](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/610)) ([ac32e7d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/ac32e7dbb9b2bb7315e4787234677e1643ef0118))

## [6.9.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.8.1...v6.9.0) (2022-10-23)


### Features

* .net7.0 support ([#604](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/604)) ([4d7d54d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/4d7d54d928ecc22b7cc7d7de50223400b00c9f10))


### Bug Fixes

* BasePathStrategy combine path bug ([0628b0f](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/0628b0f3d27d4a975cf862b8477cec73a29080b2))

## [6.8.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.8.0...v6.8.1) (2022-09-17)


### Bug Fixes

* XML comment and generation fix ([#588](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/588)) ([c1de82d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/c1de82dc9405830ae92ec331b81048a4b485e17b))

## [6.8.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.7.3...v6.8.0) (2022-08-28)


### Features

* opened efcorestore to allow overriding methods ([#577](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/577)) ([7dac251](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/7dac251b39cbaf62a5329f71b920fac2288c1ec6)), closes [#574](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/574)


### Bug Fixes

* add missing using statement to samples ([#581](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/581)) ([ec8e08e](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/ec8e08e2bc99a85d28fc8be4aa34070f8eae4437))
* adjust logic in per-tenant-authentication conventions ([e78a26f](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/e78a26fe1d3fa89b5ece8ecabcb2bce2f7a749ab))
* environment configuration in samples ([#579](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/579)) ([6df8827](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/6df882786c656108ffd4f0450c7c4fcb45cfe3fb))
* update authentication.md ([#573](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/573)) ([df55b24](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/df55b24668642dfca235071abdbf7b369c2b3a85))

## [6.7.3](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.7.2...v6.7.3) (2022-07-17)


### Bug Fixes

* drop .net 5.0 target ([#569](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/569)) ([38fa9e1](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/38fa9e1cac660822f091c3e71b1746803394308f))
* remove reliance on uncaught exceptions ([#563](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/563)) ([a675684](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/a6756842b0558b19d620f9dcd049e30841841406))


### Performance Improvements

* corrected various async/await code ([#557](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/557)) ([fe7c01b](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/fe7c01b66336e83ef5f1f108f9c3a92861135d54))

### [6.7.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.7.1...v6.7.2) (2022-04-05)


### Bug Fixes

* update scheme provider to support decorator pattern ([#551](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/551)) ([ead052a](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/ead052a45bdb414b26c0373262e9eff0b472e305))

### [6.7.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.7.0...v6.7.1) (2022-03-10)


### Bug Fixes

* use web System.Text.Json setttings and update samples ([#544](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/544)) ([266e806](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/266e806964af9b70daa7d1ed93b6b5a96c50ae5d))

## [6.7.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.6.1...v6.7.0) (2022-03-06)


### Features

* Added support for named options ([#478](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/478)) ([#534](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/534)) ([6f9528d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/6f9528d737f2803cf60f4d66112e53b5b1cb81c6))

### [6.6.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.6.0...v6.6.1) (2022-02-19)


### Bug Fixes

* change delegate strategy func return type as nullable and adds unit test ([#525](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/525)) ([80c7104](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/80c71041ad164da9ae8fb93a3ea0c68998b4e247))
* remove tenant id value generator ([#524](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/524)) ([0d3dcd8](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/0d3dcd891d23124c1589b736a0b2274d4fda060f))

## [6.6.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.5.1...v6.6.0) (2022-02-13)


### Features

* add BasePathStrategy option to rebase the AspNetCore Request.PathBase ([#510](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/510)) ([dccf414](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/dccf414c1fbb65d8a02b709460679e86c317451a))
* add nullable reference types to all projects ([#514](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/514)) ([e6141fe](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/e6141fec807025f8be51e86a82f91b4650a08aa4))
* add strategy type and store type to TenantResolvedContext ([#508](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/508)) ([ef52fc2](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/ef52fc21d05508bf4150bcfb7993aac953cd2202))


### Bug Fixes

* actually set the strategy and store types on OnTenantResolvedContext ([#509](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/509)) ([fd9029e](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/fd9029e112b1be7b2e029e56a65b88ab7ae618d6))
* remove dependency on NewtonSoft.Json ([#505](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/505)) ([f83f0b1](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/f83f0b1bf0278e91f9f4455f080fd00a2e644167))

### [6.5.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.5.0...v6.5.1) (2021-11-17)


### Bug Fixes

* ClaimStrategy validation bypass type principle changed to principal ([#493](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/493)) ([fbfd022](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/fbfd0228c8b30a5f663fd2dfade0ae1b5bda09da))

## [6.5.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.4.2...v6.5.0) (2021-11-08)


### Features

* add .NET 6 support ([#489](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/489)) ([a2d0416](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/a2d041670bf7efb198b06a864bad0a4cfc490a0c))

### [6.4.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.4.1...v6.4.2) (2021-10-25)


### Bug Fixes

* change Options types from internal to public ([#483](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/483)) ([af9521d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/af9521d993ce1c0369662c8db26d790c06c521f3))

### [6.4.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.4.0...v6.4.1) (2021-10-11)


### Bug Fixes

* options not validating ([d4c6f30](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/d4c6f30d8d78b9e1c42a627f426a8ca867bc860f))

## [6.4.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.3.1...v6.4.0) (2021-10-07)


### Bug Fixes

* ClaimStrategy bypass cookie principal validation ([#475](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/475)) ([cd38a7f](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/cd38a7f25f3eb4ccbf3fcc546cf93f2d2463df39))


### Features

* add optional parameter to specify the ClaimStrategy authentication scheme. ([#398](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/398)) thanks @Valks! ([d74ae41](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/d74ae41a71b9df6a95a711ef3bad6d4ebc9f73f7))

### [6.3.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.3.0...v6.3.1) (2021-09-30)


### Bug Fixes

* revert some platform targets to netstandard ([#469](https://github.com/Finbuckle/Finbuckle.MultiTenant/issues/469)) ([aceff1d](https://github.com/Finbuckle/Finbuckle.MultiTenant/commit/aceff1d73540b22ef64c6cec0fd50e43eff5387b))

## [6.3.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.2.0...v6.3.0) (2021-09-06)

### Changes

- Removed support for .NET Core 2.1 which ended Microsoft support in August 2020.
- Retargeted specifically to .netcoreapp3.1 and .net5.0 across all packages.
- Added `AdjustKey`, `AdjustIndex`, `AdjustAlIndexes`, `AdjustUniqueIndexes` methods to be chained off `IsMultiTenant` in EFCore functionality. They add the implicit `TenantId` to the respective key/indexes.
- Reverted generic version of `IsMultiTenant` back to non-generic version for more flexibility.
- Improved tenant resolution logging functionality and performance. Thanks to **@lahma**!
- Fixed a bug with `InMemoryStore` implementation of `TryUpdate`. Thanks to **@mphill**!
- Fixed a bug where `ConfigurationStore` would throw an exception if there was no default section in the config.
- Fixed a bug where ASP.NET Core Identity security stamp validation would force user logout and raise exceptions. Thanks to **@Nivalux** for finding the root cause of this bug.
- Fixed a bug where `MultiTenantOptionsManager<TOptions>` was internal instead of public.
- Fixed problematic references in sample projects.
- Updated and improved documentation.
- Updated and improved tests.
- Added various project files for .NET Foundation on-boarding.

## [6.2.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.1.0...v6.2.0) (2021-02-16)

### Changes

- Added a new events system. See PR #359 Thanks to **@natelaff**!
- Some internal refactoring.
- Various documentation fixes.
- Added sourcelink to allow debugging into remote source code.
- Added a security policy.

## [6.1.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v6.0.0...v6.1.0) (2020-11-10)

### Changes

- .NET 5.0 support.
- New `DistributedCacheStore` uses the ASP.NET Core distributed cache for tenant resolution.
- New `HeaderStrategy` uses HTTP headers for tenant resolution. Thanks to **@natelaff**!
- Support for inheritance in multitenant Entity Framework Core entity. Thanks to **@rchamorro**!
- Fixed a conflict between ClaimStrategy and per-tenant authentication.
- Updated docs, samples, and unit tests.

## [6.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v5.0.4...v6.0.0) (2020-09-08)

### Changes

- Customizable `TenantInfo`. Implement `ITenantInfo` as needed or use the basic `TenantInfo` implementation. Should work with most strategies and stores. This was a major overhaul to the library. See docs for more information.
- Changed NuGet structure: use `Finbuckle.MultiTenant.AspNetCore` for web apps and if needed add `Finbuckle.MultiTenant.EntityFrameworkCore`.
- `WithPerTenantAuthentication` - Adds support for common per-tenant authentication scenarios. See docs for full details.
- Multiple strategies and stores can be registered. They will run in the order registered and the first tenant returned by a strategy/store combination is used.
- New `ClaimStrategy` checks for a tenant claim to resolve the tenant.
- New `SessionStrategy` uses a session variable to resolve the tenant.
- Refactored `InMemoryStore`, removed deprecated configuration functionality.
- Improved Blazor support.
- Improved support for non ASP.NET Core use cases.
- Removed support for ASP.NET 3.0.
- Removed `FallbackStrategy`, `StaticStrategy` is a better alternative.
- Bug fixes, refactors, and tweaks.
- Improved unit tests.
- Updated and improved documentation.
- Updated sample. Removed some older ASP.NET Core 2.1 samples.

## [5.0.4](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v5.0.3...v5.0.4) (2020-02-12)

### Changes

- Fixed a conflicting assembly and NuGet versions.
- Minor documentation fix.

## [5.0.3](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v5.0.1...v5.0.3) (2020-01-21)

### Changes

- Fixed a bug where documented static methods were internal rather than public.
- Minor documentation fix.

## [5.0.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v5.0.0...v5.0.1) (2020-01-15)

### Changes

- Updated for [.NET Core January 2020 Updates](https://devblogs.microsoft.com/dotnet/net-core-january-2020/) adding support for .NET Core 2.1.15, 3.0.2, and 3.1.1.
- Updated dependencies as recommended in security notices for [.NET Core January 2020 Updates](https://devblogs.microsoft.com/dotnet/net-core-january-2020/).
- *Finbuckle.MultiTenant.AspNetCore* targets `netcoreapp3.1`, `netcoreapp3.0`, and `netcoreapp2.1`.
- *Finbuckle.MultiTenant.Core* targets `netstandard2.1` and `netstandard2.0`.
- *Finbuckle.MultiTenant.EntityFrameworkCore* targets `netstandard2.1` and `netstandard2.0`.

## [5.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v4.0.0...v5.0.0) (2020-01-12)

### Changes

- Added support for ASP.NET Core 3.1.
- Major refactor of how Entity Framework multitenant data isolation works. No longer need to derive from `MultiTenantDbContext` greatly improving flexibility. `IdentityMultiTenantDbContext` reworked under this new model and no longer requires or recommends use of multitenant support classes, e.g. `MultiTenantIdentityUser`. Attempted to minimize impact, but if using `IdentityMultiTenantDbContext` **this may be a breaking change!** Thanks **@GordonBlahut**!
- Simplified `EFCoreStore` to use `TenantInfo` directly. **This is a breaking change!**
- Fixed a bug with user id not being set correctly in legacy `IdentityMultiTenantDbContext`.
- Added `ConfigurationStore` to load tenant information from app configuration. The store is read-only in code, but changes in configuration (e.g. appsettings.json) are picked up at runtime. Updated most sample projects to use this store.
- Deprecated `InMemoryStore` functionality that reads from configuration.
- Added `HttpRemoteStore` which will make an http request to get a `TenantInfo` object. It can be extended with `DelegatingHandler`s (i.e. to add authentication headers). Added sample projects for this store. Thanks to **@colindekker**!
- Fixed an exception with OpenIdConnect remote authentication if "state" is not returned from the identity provider. The new behavior will result in no tenant found for the request.
- Updated samples.
- Updated documentation.
- Updated unit tests to check against all valid project targets.
- Symbols package included for debugging.

## [4.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v3.2.0...v4.0.0) (2019-09-24)

### Changes

- Added support for ASP.NET Core 3! Valid project targets are `netcoreapp3.0`, `netcoreapp2.0`, and `netcoreapp2.1`.
- Added a sample app for ASP.NET 3 highlighting the route strategy improvements due to the endpoint routing mechanism.
- Fixed a bug where route strategy could throw an exception when used with Razor Pages. Thanks @stardocs-services!
- Support for configuring multiple multitenant strategies. Each will be tried in the order configured until a non-null tenant identifier is returned. The exception is the fallback strategy which always goes last.
- Refactored component assemblies for better dependency control. EFCore can be excluded by referencing `Finbuckle.MultiTenant.AspNetCore` instead of `Finbuckle.MultiTenant`.
- Updated documentation.
- Updated unit tests to check against all valid project targets.
- Symbols package included for debugging.

## [3.2.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v3.1.0...v3.2.0) (2019-09-08)

### Changes

- Added support for any preexisting global query filters in `MultiTenantDbContext` and `MultiTenantIdentityDbContext`. Thanks @nbarbettini!
- Exposed the inner stores and strategies as a property on the respective `StoreInfo` and `StrategyInfo` properties of `MultiTenantContext`. Previously you could only access the wrapper object for each. Thanks @WalternativE!
- Fixed certain methods on `MultiTenantOptionsCache` to be external as originally intended. Thanks @chernihiv!
- Fix a bug with `TryUpdateAsync` in the wrapper store. Thanks @steebwba!
- Updated documentation and fixed typos. Thanks @MesfinMo!

## [3.1.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v3.0.1...v3.1.0) (2019-06-09)

### Changes

- Added a strategy wrapper that handles validation and logging for the active strategy. When implementing `IMultiTenantStrategy` basic validation and logging are automatically provided.
- Added the delegate strategy that accepts a lambda to return the tenant identifier. Configure by calling `WithDelegateStrategy(...)`.
- Added the fallback strategy that provides a tenant identifier if the normal strategy (or remote authentication, if applicable) fails to resolve a tenant. Configure by calling `WithFallbackStrategy(...)`.
- Added `TrySetTenantInfo` as an extension method to `HttpContext`. This will set the `TenantInfo` provided as the current tenant for the request and can optionally reset the service providers so that scoped services are regenerated under the new tenant.
- Updated and improved documentation and sample projects.
- Miscellaneous bug fixes, code improvement, and unit tests.
- Thanks to @nbarbettini for contributing to this release.

## [3.0.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v3.0.0...v3.0.1) (2019-05-05)

### Changes

- Refactored the global query filter used in `MultiTenantDbContext` and `MultiTenantIdentityDbContext` (Thanks @GordonBlahut!) for better performance and code quality.
- Removed custom `IModelCacheKeyFactory` as it is no longer needed due to the global query filter changes.
- Updated documentation and samples.

## [3.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v2.0.2...v3.0.0) (2019-04-01)

### Changes

- Allow resetting option cache per-tenant. This is a breaking change.
- Host strategy can match entire domain as a special case (prior it only matched a single host segment).
- Added a sample project demonstrating a common login page shared by all tenants.
- Overhauled documentation.
- Updated unit and integration tests.
- Switch to Apache 2.0 license.

## [2.0.2](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v2.0.1...v2.0.2) (2019-02-05)

### Changes

- Fixed bug in Identity where `UserLogins` primary key was not adjusted for multitenant usage.
- Updated and Fixed the IdentityDataIsolation sample project.
- General code and test cleanup.

## [2.0.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v2.0.0...v2.0.1) (2019-01-07)

### Changes

- Fixed bug where the `TenantInfo` constructor did not save the passed `Items` collection.
- Tested for compatibility with ASP.NET Core 2.2.
- Updated samples for ASP.NET Core 2.2.
- Cleaned up library dependencies to target ASP.NET Core 2.1 or greater.

## [2.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v1.2.0...v2.0.0) (2018-12-03)

### Changes

- Changed `TenantContext` to `MultiTenantContext` which includes `TenantInfo`, `StrategyInfo`, and `StoreInfo` properties.
- Namespace changes (e.g. use of `Microsoft.Extensions.DependencyInjection` namespace for `Configure` and `ConfigureServices` methods).
- Additional and improved unit tests.
- Updated sample project dependencies.
- Various other internal improvements to code and bug fixes.
- `TryUpdate` method added to `IMultiTenantStore` interface.
- Added `EFCoreStore` which allows an Entity Framework Core database context as the tenant store.
- Added sample project demonstrating use of `EFCoreStore`.
- Custom can be configured with custom dependency injection lifetime (single, scoped, or transient) via `WithStore` method overloads.
- Custom stores automatically receive logging and error support via internal use of `MultiTenantStoreWrapper`.
- Use of async/await for strategy execution for improved performance.
- Custom strategies can be configured with custom dependency injection lifetime (single, scoped, or transient) via `WithStrategy` method overloads.
- Moved route configuration for RouteStrategy from `UseMultiTenant` to `WithRouteStrategy`.

## [1.2.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v1.1.1...v1.2.0) (2018-07-22)

### Changes

- Added variants of `MultiTenantIdentityDbContext` which allows more flexible integration with Identity (Thanks @Cpcrook!)
- Added sample project for data isolation with Identity
- Minor refactoring and more unit tests
- Various bug fixes

## [1.1.1](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v1.1.0...v1.1.1) (2018-05-22)

### Changes

- Fixed bug affecting per-tenant data isolation using a shared database
- Added sample project for data isolation
- Added new constructors for `MultiTenantDbContext` and `MultiTenantIdentityDbContext`

## [1.1.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/compare/v1.0.0...v1.1.0) (2018-04-22)

### Changes

- Remote authentication support
- Strategy improvements
- Store improvements
- Per-tenant options improvements
- Logging support
- Updated samples
- Improved unit and integration tests
- Switch to Apache 2.0 license

## [1.0.0](https://github.com/Finbuckle/Finbuckle.MultiTenant/tree/v1.0.0) (2018-01-01)

### Changes

- Initial release
