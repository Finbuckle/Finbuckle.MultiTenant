# What's New in v<span class="_version">11.0.2</span>

> This page only lists release update details specific to v<span class="_version">11.0.2</span>. [Release update details for all releases are shown in the history page.](History)

<!--_release-notes-->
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



<!--_release-notes-->
