# ERP063 / ERP066-b handoff

ERP066-b supersedes ERP066-a/065/064. New numbers are ASCII `yyDDDssss` (9 digits), item `header + ordinal D2` (11 digits). `PersianCalendar.GetDayOfYear` is authoritative, never illustrative invalid-day examples. Year counter is 0001–9999, shared across every customer/group/day in the Persian year; maximum 99 items. OrderDate is the user's business date, not the numbering clock.

## Explicit date basis prerequisite

ERP-067 explicitly approves **Asia/Tehran** as the numbering timezone. `Sales:NumberingTimeZoneId` (`Sales__NumberingTimeZoneId` environment variable) defaults to Asia/Tehran when omitted or blank; an explicitly invalid identifier returns 503 `sales_unavailable`. There is no host-local timezone fallback. Numbering derives the date from injected `TimeProvider.GetUtcNow()` converted into that zone once per creation. Audit timestamps remain UTC. Ignored Development configuration has not yet been updated.

## API / parent UI contract

- POST `/api/sales/orders`: existing body plus required-positive JSON `headerProductGroupId` (long). Existing `orderNumber` input remains for source compatibility but is ignored; submit empty string. Product group validated against grouping 576; every product must come from that group's products. Request items unchanged (`productId`, `quantity`, `unitId`, `notes`).
- POST response and GET `/api/sales/orders/{id}` include server `orderNumber`, `headerProductGroupId`, and each item's `itemNumber`. Readback display is readonly and cannot resubmit. Existing snapshot names `CustomerNumber/Name`, `ProductNumber/Name` are retained, not duplicated.
- GET `/api/sales/orders`: `page` (1-based), `pageSize` (1–100), optional `customerId`, `headerProductGroupId`, `orderNumber` (substring), inclusive business `dateFrom` / `dateTo` (`yyyy-MM-dd`); `sortBy` allowlist `id`, `orderNumber`, `orderDate`, `customerName`; `descending` boolean (default true). Stable Id tie-breaker. Response `{items,totalCount,page,pageSize}`; list rows `{id,orderNumber,customerId,customerName,headerProductGroupId,orderDate,orderStatusId,totalQuantity}`.
- Validation 400 `sales_validation`; exhaustion/uniqueness 409 `sales_conflict`; prerequisite failure 503 `sales_unavailable`.
- Registry `sales-order-list`, title «لیست سفارشات», module «فروش» (ERP-069 reversed the ERP-060 Planning placement), existing sales permission key. ServerData MudDataGrid row click opens `SalesOrderWindow OrderId=...`, loads exact order via GET rather than POST.

## Schema / migration

Context `SalesDbContext`, migration `20261213122943_SalesHeaderGroupAndYearNumbering`. Generated idempotent script `docs/sales-numbering-migration.sql` includes existing sales history and this additive migration. Existing order numbers and all historical data are preserved (OrderNumber column stays nvarchar(50) for legacy values; global unique index already exists and remains unfiltered). New nullable `SalesOrder.HeaderProductGroupId` and nullable `SalesOrderItem.ItemNumber varchar(11)` allow unknown legacy values without inventing backfills. ItemNumber unique filtered non-null index applies to every new item. New `sales.SalesOrderYearCounter` has integer identity, unique full PersianYear, bounded LastValue 0–9999 and six audit fields with existing audit-user FKs. No security schema creation/alteration in application migrations.

Allocation uses transaction-owned `sys.sp_getapplock` on full Persian year, then reads/creates/increments that year's counter, assigns order/items, and commits all together. Failed order insert rolls back allocation; first-row concurrent initialization is serialized. No MAX+1. A manual legacy number colliding with a generated number is rejected by global unique index, never overwritten. Do not manually soft-delete/reset counters.

Generate/check only (no target writes):

```sh
dotnet build src/Erp.Infrastructure --nologo
dotnet ef migrations has-pending-model-changes --project src/Erp.Infrastructure --startup-project src/Erp.Infrastructure --context SalesDbContext --no-build
```

Parent owns approved target migration, host refresh, real gateway create with two items, SQL/API readback and screenshots. No live target migration or host restart performed here. Verify target `sales.SalesOrderYearCounter`, new columns/index and migration history before live create.

## Executed evidence

- Actual system clock formatter test: UTC 2026-12-13, Persian year 1405, actual day 268, **052680001**, item **05268000101** (9/11 digits). Separate known date tests include leap-year day 366 and new-year day 001.
- Local Docker SQL Server 2022 isolated randomly named `ERP_Numbering_Test_*` database only: applied actual sales migrations; 24 concurrent independent DbContexts produced unique numbered orders; persisted/read group and item numbers; failed FK insertion preserved counter; exhaustion blocked insert; pagination/filter/tie sorting exercised. Fixture database dropped in finally. Never connected this test to ignored Erp2 target configuration.
- Ordinary full suite skips this opt-in SQL test without `ERP_NUMBERING_TEST_CONNECTION`; it was separately executed with approved local-container credentials without printing them.

## Known follow-up verification

Parent must approve numbering timezone before live creation. UI screenshot/real live two-item acceptance pending parent-owned server refresh; no claim that compiled UI has been loaded by running hosts.
