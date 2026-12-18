# ERP-056/057/058 sales implementation evidence

# ERP-069 ownership reversal (supersedes ERP-060)

ERP-060 had moved the sales customer-need form to the **Planning (برنامه‌ریزی)** module. ERP-069 (owner approval) reverses that: the form is back under **Sales (فروش)** with the launcher label **فروش ← ثبت سفارش مشتری**. Boundary: Sales = ثبت نیاز مشتری (customer need registration); Planning = a separate module for sourcing (warehouse/production + readiness date). The existing code and database schema remain under the current `sales` names; no rename is performed. The order list window also lives under Sales.


Independent `SalesDbContext`, schema `sales`, separate migration history `sales.__EFMigrationsHistory`.
Tables: SalesType, Unit, OrderStatus, SalesOrder, SalesOrderItem. Each has integer identity and six audit fields. All actor FKs reference existing `security.User` with RESTRICT; the reference-only mapping is excluded from sales migrations. Never seed the development actor in security. Creation in bypass explicitly checks existing User Id=1.

OrderNumber is unique across tombstones. Nullable RahkaranProformaId has filtered uniqueness. Item FK has physical cascade; shared approved audit interceptor converts tracked deletes to soft deletion, and item query filter hides children when their order is deleted. Lookup FK deletion is restricted. Deterministic initial lookup rows use null creator and constant UTC date.

## Rahkaran contract provenance

Parent agent supplied observed live HTTP 200 root-array shapes after owner restored ignored configuration:
- `api/customers?state=2`: map `id`, `number`, `customerName` (not `displayName`).
- `api/sales/product-groups?groupingId=576`: map `entityGroupId`, `code`, `name`.
- `api/sales/product-groups/{entityGroupId}/products?groupingId=576`: map `productId`, `number`, `name`.

Test fixture values are synthetic, matching these observed field names/types; they are not saved real customer data. Parser is strict about mapped required properties and root array; no permissive alias fallback. No local customer/product tables. Order stores customer/product identifiers and title/number snapshots.

Gateway uses `Rahkaran:BaseUrl` (fallback approved private URL), `Rahkaran:ApiKey` as X-Api-Key, `Rahkaran:TimeoutSeconds` (default 15, bounded 1..60), `Rahkaran:LookupCacheTtlSeconds` (default 300, bounded 1..3600); redirects are disabled to prevent key leakage. Credentials are never committed. No local ignored config was edited by this implementation.

## Security integration

Existing bypass identity/interceptor reused unchanged. Sales API requires authenticated administrator in secure mode pending approved sales permission catalog. Window carries `sales.orders.sales_order`; bypass existing registry hides security windows and permits sales. This temporary API role restriction is explicit, not a claim that sales permission nodes were provisioned.

## Verification boundaries

Generated idempotent SQL: `docs/sales-schema.sql`. Model pending-change check reports no changes. No remote migrations/database writes executed. Initial focused tests observed failures before first implementation of domain, application, model, gateway unavailability, API and registry paths. Later added create/read and parsing/cache regression coverage.

Full .NET build and test plus Node regression run locally. Browser, live curl create/read, SQL Server application/readback are separate parent verification work; do not infer them from these tests. The unit create/read store is an in-process test double, not a relational integration test.

## Remaining acceptance gaps

- API create/read relational integration test and UI interaction/validation render tests need deeper coverage.
- SQL Server schema is generated, not applied; local/remote audit actor existence must be confirmed before registration succeeds.
- Secure sales permission catalog/role assignment requires architect decision (API currently administrator-only).
- Browser screenshot and live API create/read not performed by this implementing subagent.
