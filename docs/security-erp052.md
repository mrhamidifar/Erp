# ERP-052 — integer identities and six-field audit

## Approved contract

All 14 security tables implement `IAuditedEntity`: `CreatedBy`/`ModifiedBy`/`DeletedBy` are nullable `int` foreign keys to `security.User` with restricted deletion; `CreatedAt` is required UTC `datetime2`; `ModifiedAt` and `DeletedAt` are nullable UTC `datetime2`. CLR uses `DateTimeOffset`, converted to UTC `DateTime` for SQL Server. There is no `IsDeleted`.

Standalone `int IDENTITY` primary keys: User, Role, UserClaim, RoleClaim, NodeKind, ActionCatalog, PermissionNode, RolePermission, SecuritySetting, RefreshToken, LoginAudit. SecuritySetting.Key remains unique; RolePermission has a filtered unique live (RoleId, NodeId) index. Standard Identity composite primary keys are explicitly approved: UserRole(UserId,RoleId), UserLogin(LoginProvider,ProviderKey), UserToken(UserId,LoginProvider,Name). Every FK is int, including RefreshToken.ReplacedByTokenId. ReplacedByTokenHash is non-FK historical metadata. RefreshToken.FamilyId remains a Guid correlation identifier, never a PK/FK. Browser/desktop opaque instance identifiers and Identity random security stamps are not database keys.

## Persistence semantics

`SecurityAuditInterceptor` stamps the authenticated `sub` claim, or null for anonymous/system/bootstrap writes. Creation metadata is immutable. EF deletion becomes a timestamped soft delete; business/Identity query filters exclude tombstones. Permission snapshots include deleted ancestors solely to deny their entire subtree; deleted roles and memberships do not grant. PermissionVersion increments remain transactional and explicitly stamp modification audit because raw SQL bypasses interceptors. Bulk refresh revocations likewise explicitly stamp modification fields.

LoginAudit is append-only evidence: modification and deletion through EF SaveChanges are rejected, and history is not globally filtered. Six audit fields still exist; modification/deletion remain null. Refresh history likewise has no global deletion filter: hiding a revoked/reused token would defeat family reuse detection. Revocation is not deletion. There are no public audit deletion routes. These application guards are not a substitute for restricted database permissions; raw SQL/ExecuteUpdate can bypass interceptors.

AuditedUserStore uses filtered Identity membership lookup (Identity's default FindAsync bypasses filters) and restores an existing composite membership on reassignment instead of inserting a duplicate key. Page creation flushes the identity parent inside the existing serializable transaction before creating its default `main` child.

## Migration / handover

New migration: `20261213055042_ERP052IntegerKeysAndAudit`; InitialSecurity is unchanged. SQL Server cannot ALTER a GUID into an IDENTITY column, so the architect-approved bootstrap-only reset drops/recreates security tables after removing their FKs, deterministically reseeds 43 permission nodes / 5 kinds / 12 actions / 8 settings and the administrator role/grant. Existing setting values are captured/restored transactionally. User/admin credentials are never seeded in migration: runtime bootstrap must recreate the first admin using ignored development configuration or environment. Existing sessions/login evidence/users are intentionally removed under the approved seeds/admin-only assumption. Take a verified backup and independently confirm that assumption before applying. Down deliberately refuses to fabricate former GUID identities; restore backup instead.

Implementation ran model/SQLite/API-factory tests only. No API server, bootstrap against SQL Server, database update or remote DB call was run. EF generation used an explicit nonconnecting loopback placeholder and Infrastructure as startup project. Generated SQL is for parent review/application, not evidence of applied schema. EF tooling 10.0.14 reports older than runtime 10.0.16; build remains warning-free.
