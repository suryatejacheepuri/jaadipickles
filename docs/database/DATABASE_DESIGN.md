# Database design

SQL Server, designed with EF Core code-first migrations. The full schema for every entity in the
brief (section 14) exists **now**, including the ones whose features come in later phases. It ships
as one migration, `InitialSchema`, which has been applied to SQL Server 2022.

Later phases will add behaviour, not restructure tables. Changes go through new, reviewed
migrations.

## Conventions

| Topic | Convention |
|---|---|
| Schemas | `auth` (identity), `catalog`, `sales` (carts, addresses, wishlists, orders), `payments`, `marketing` (coupons, banners), `platform` (notifications, audit, outbox). EF migrations history lives in `platform.__EFMigrationsHistory`. |
| Keys | `uniqueidentifier` primary keys generated in the application. `AuditLogs` uses a `bigint` identity because it is append-only and high volume. |
| Money | `decimal(18,2)` in INR. Tax rates are `decimal(5,2)` percent. |
| Time | `datetimeoffset`, always UTC (`*AtUtc` columns). `CreatedAtUtc`/`UpdatedAtUtc` are stamped by `AuditableEntityInterceptor`. |
| Enums | Stored as strings (`nvarchar(32)`) so data is readable and reordering enums can't corrupt rows. |
| Concurrency | `rowversion` column on aggregates that are updated concurrently: `Users`, `RefreshTokens`, `Products`, `ProductVariants`, `Inventory`, `Carts`, `Coupons`, `Orders`, `Payments`. EF uses it for optimistic concurrency; conflicts surface as `DbUpdateConcurrencyException` and are retried or reported. |
| Uniqueness | Enforced by unique indexes. Optional unique values use filtered indexes (`WHERE ... IS NOT NULL`). Violations (SQL errors 2601/2627) are translated to `UniqueConstraintViolationException`, so duplicate sign-ups racing each other still return a clean `409`. |
| Deletes | Catalogue and orders are never hard-deleted by the application: products are `Archived`, categories deactivated. FKs from orders/payments use `NO ACTION` so history can't be removed by accident; `CASCADE` is limited to owned children (cart items, user tokens, images). |
| Secrets | No plain-text passwords or tokens anywhere: password hashes (PBKDF2), refresh and security tokens are stored as SHA-256 hashes. |

## Entity relationships

```mermaid
erDiagram
  Users ||--o{ UserRoles : has
  Roles ||--o{ UserRoles : grants
  Users ||--o{ RefreshTokens : "signs in with"
  Users ||--o{ UserSecurityTokens : "verifies / resets with"
  Users ||--o{ Addresses : saves
  Users ||--o| Carts : owns
  Users ||--o| Wishlists : owns
  Users ||--o{ Orders : places
  Users ||--o{ Notifications : receives

  Categories ||--o{ Categories : "parent of"
  Categories ||--o{ Products : contains
  Categories ||--o{ CategoryAttributeDefinitions : "expects"
  AttributeDefinitions ||--o{ CategoryAttributeDefinitions : ""
  AttributeDefinitions ||--o{ ProductAttributes : defines
  TaxClasses ||--o{ Products : taxes
  Products ||--o{ ProductImages : shows
  Products ||--o{ ProductVariants : "sold as"
  Products ||--o{ ProductAttributes : describes
  ProductVariants ||--|| Inventory : stocks
  ProductVariants ||--o{ PriceHistory : "price changes"
  ProductVariants ||--o{ CartItems : ""
  ProductVariants ||--o{ WishlistItems : ""
  ProductVariants ||--o{ OrderItems : "snapshotted in"

  Carts ||--o{ CartItems : contains
  Wishlists ||--o{ WishlistItems : contains
  Coupons ||--o{ Orders : "applied to"
  Orders ||--o{ OrderItems : contains
  Orders ||--o{ OrderStatusHistory : "transitions"
  Orders ||--o{ Payments : "paid by"
  Payments ||--o{ PaymentTransactions : logs
  Payments ||--o{ Refunds : "refunded by"
```

## Entities

The brief's section 14 entities are all present. Six supporting tables were added where the
requirements needed them: `UserSecurityTokens`, `TaxClasses`, `AttributeDefinitions`,
`CategoryAttributeDefinitions`, `OrderStatusHistory` and `WishlistItems`.

### Identity (`auth`)

- **Users**: name, email (+ normalized upper-invariant form, unique), mobile in E.164 `+91XXXXXXXXXX`
  (unique), password hash, email/mobile confirmation flags, status (`Active`, `Suspended`,
  `Deactivated`), lockout (`AccessFailedCount`, `LockoutEndUtc`), `SecurityStamp` (rotated on
  password change), last sign-in.
- **Roles / UserRoles**: seeded roles `Customer`, `Admin`, `CatalogManager`, `OrderManager` with fixed
  ids; many-to-many.
- **RefreshTokens**: SHA-256 hash of the token (unique), `FamilyId` for rotation chains, per-token and
  family expiry, revocation time/reason (`Rotated`, `Logout`, `ReuseDetected`, `PasswordChanged`,
  `AdminRevoked`), `ReplacedByTokenId`, client IP and user agent for audit.
- **UserSecurityTokens**: hashed single-use tokens for `EmailVerification` and `PasswordReset` with
  expiry and `ConsumedAtUtc`.

### Catalogue (`catalog`)

- **Categories**: self-referencing hierarchy (subcategories), unique slug, display order, visibility,
  active and show-in-navigation flags, image and banner image, SEO title/description/keywords. Categories are rows, never code.
- **AttributeDefinitions / CategoryAttributeDefinitions**: configurable food attributes (ingredients,
  spice level, shelf life, storage, veg/non-veg, allergens, best-before...) with a data type
  (`Text`, `LongText`, `Number`, `Boolean`, `SingleSelect`, `MultiSelect`, `Date`, `Duration`),
  allowed options and unit. Categories declare which attributes apply and which are required, so
  different foods carry different attributes without schema changes.
- **Products**: name, unique slug, short/long description, category and optional subcategory, tax
  class, status (`Draft`, `Published`, `Unpublished`, `Archived`), featured/bestseller/new-arrival
  flags, SEO fields, `PublishedAtUtc`.
- **ProductImages**: ordered gallery with alt text, a primary flag, and optional variant-specific images.
- **ProductVariants**: per pack size (e.g. 250 g / 500 g / 1 kg): unique SKU, net weight, `BasePrice`
  (MRP), `SellingPrice`, optional `DiscountPrice`, `PriceVersion` (incremented on every price
  change, used to detect stale carts), exactly one default variant per product (filtered unique
  index). Checks enforce `Discount ≤ Selling ≤ Base` and non-negative prices.
- **ProductAttributes**: value of an attribute definition for a product (one per pair).
- **Inventory**: 1:1 with variant: on-hand, reserved (held by unpaid orders), low-stock threshold,
  `TrackInventory`. Checks keep `0 ≤ Reserved ≤ OnHand`. `rowversion` guards concurrent stock changes.
- **PriceHistory**: append-only record of every price change: old/new prices, who changed it, reason,
  and the price version.
- **TaxClasses**: GST classes with HSN code and rate (0–100 %).

### Sales (`sales`)

- **Carts / CartItems**: one active cart per user (or per guest id), lines per variant with quantity
  (1–100) and the `PriceVersion`/unit price the customer last saw, so price changes can be detected
  and shown before checkout.
- **Addresses**: saved delivery addresses with Indian PIN code, state, landmark, default flag.
- **Wishlists / WishlistItems**: one wishlist per user; each product at most once (optionally with a preferred variant).
- **Orders**: human-friendly unique `OrderNumber`, status (`PendingPayment`, `Confirmed`,
  `Processing`, `Packed`, `Shipped`, `OutForDelivery`, `Delivered`, `Cancelled`, `PaymentFailed`,
  `Returned`), payment status (`Pending`, `Authorized`, `Paid`, `Failed`, `PartiallyRefunded`,
  `Refunded`), server-calculated totals (subtotal, discount, tax, shipping, grand total), coupon
  code, customer contact snapshot, **owned shipping-address snapshot** (`ShipTo_*` columns on the
  order row), carrier/tracking number/URL, estimated delivery date, an idempotency key unique per
  user, and placed/paid/cancelled/delivered timestamps.
- **OrderItems**: **price snapshot** of each line: product name, variant label, SKU, unit price, tax
  rate and amount, discount and line total. Later catalogue price changes never alter confirmed
  orders.
- **OrderStatusHistory**: every status transition with actor and note, for the timeline and audit.

### Payments (`payments`)

- **Payments**: one row per payment attempt for an order (`AttemptNumber`), provider (`Razorpay`),
  provider order id and provider payment id (each unique, filtered), amount/currency, method, status
  (`Created`, `Attempted`, `Authorized`, `Captured`, `Failed`, `Cancelled`, `Refunded`,
  `PartiallyRefunded`), failure code/reason, captured-at timestamp.
- **PaymentTransactions**: append-only log of every interaction (`ProviderOrderCreated`,
  `CheckoutCallback`, `Webhook`, `Capture`, `Refund`, `StatusPoll`), raw payload, signature validity,
  and `ProviderEventId` (**unique**, filtered) for duplicate-webhook protection.
- **Refunds**: amount, reason, provider refund id (unique, filtered), status (`Requested`, `Pending`,
  `Processed`, `Failed`), who requested it.

### Marketing (`marketing`)

- **Coupons**: unique code, type (`Percentage`, `FixedAmount`, `FreeShipping`), value, minimum order,
  maximum discount, validity window, usage limits and count (checked ≤ limit), active flag.
- **Banners**: placement (`HomeHero`, `HomePromo`, `CategoryTop`, `Announcement`), title/subtitle,
  desktop and mobile images, link, CTA label, display order, schedule window, active flag. Nothing on
  the storefront home page is hardcoded.

### Platform (`platform`)

- **Notifications**: per-user in-app notifications (e.g. "price changed in your cart") with type, message, optional link and JSON data, and read state.
- **AuditLogs**: append-only: actor, action (e.g. `auth.sign_in_succeeded`, `auth.refresh_token_reuse_detected`),
  entity type/id, old/new values as JSON, IP, user agent, correlation id. Never contains passwords or tokens.
- **OutboxMessages**: transactional outbox: type, JSON payload, occurred/processed timestamps,
  attempt count and last error. Written in the same transaction as the business change, dispatched
  after commit (Phase 4).

## Query and integrity rules

- **Projections, not entity graphs**, for reads (e.g. `/account/me` selects only profile fields).
  Collections are paged on the server, with cursor/keyset pagination for large lists (indexes such
  as `IX_Orders_UserId_PlacedAtUtc` and `IX_Products_CategoryId_Status_...` support it).
- **No N+1**: list endpoints load related data with explicit `Include`/projection in one query or
  split queries. This will be enforced by integration tests as those endpoints arrive.
- **Transactions** for critical operations: registration (user + role + verification token + audit),
  login (lockout counters + token + audit), refresh rotation, and later checkout (order + reservation
  + payment) and payment confirmation.
- **Optimistic concurrency** for inventory and pricing: price changes increment `PriceVersion` and
  write `PriceHistory` in one transaction; stock reservations update `Inventory` guarded by
  `rowversion` and the reserve ≤ on-hand check constraint.
- **Idempotency**: `(Orders.UserId, IdempotencyKey)`, `PaymentTransactions.ProviderEventId`,
  `Payments.ProviderOrderId`/`ProviderPaymentId` and `Refunds.ProviderRefundId` are unique, so retried requests and repeated webhooks can't create
  duplicates.

## Verification

- `dotnet tool run dotnet-ef database update` applied `InitialSchema` to SQL Server 2022 (Docker) on
  2026-12-17. The live database had 31 application tables, 102 indexes, 38 foreign keys and
  24 check constraints. The reference below was generated from the live database catalog.
- Integration tests create a fresh database per test host with `Database.MigrateAsync()` on SQL Server
  in Testcontainers, so every CI run re-verifies the migration.

## Schema reference (generated from the migrated database)

#### `auth.RefreshTokens`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| UserId | uniqueidentifier | no |  |
| TokenHash | char(64) | no |  |
| FamilyId | uniqueidentifier | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| ExpiresAtUtc | datetimeoffset | no |  |
| FamilyExpiresAtUtc | datetimeoffset | no |  |
| CreatedByIp | varchar(64) | yes |  |
| UserAgent | nvarchar(512) | yes |  |
| RevokedAtUtc | datetimeoffset | yes |  |
| RevokedByIp | varchar(64) | yes |  |
| RevocationReason | varchar(32) | yes |  |
| ReplacedByTokenId | uniqueidentifier | yes |  |
| RowVersion | rowversion | no |  |

Indexes: `PK_RefreshTokens` PK (Id); `IX_RefreshTokens_ExpiresAtUtc` INDEX (ExpiresAtUtc); `IX_RefreshTokens_FamilyId` INDEX (FamilyId); `IX_RefreshTokens_TokenHash` UNIQUE (TokenHash); `IX_RefreshTokens_UserId_RevokedAtUtc` INDEX (UserId, RevokedAtUtc)

Foreign keys: (UserId) → `auth.Users` ON DELETE CASCADE

#### `auth.Roles`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| Name | nvarchar(64) | no |  |
| NormalizedName | nvarchar(64) | no |  |
| Description | nvarchar(256) | no |  |

Indexes: `PK_Roles` PK (Id); `IX_Roles_NormalizedName` UNIQUE (NormalizedName)

#### `auth.UserRoles`

| Column | Type | Nullable | Default |
|---|---|---|---|
| UserId | uniqueidentifier | no |  |
| RoleId | uniqueidentifier | no |  |
| AssignedAtUtc | datetimeoffset | no |  |

Indexes: `PK_UserRoles` PK (UserId, RoleId); `IX_UserRoles_RoleId` INDEX (RoleId)

Foreign keys: (RoleId) → `auth.Roles` ON DELETE NO ACTION; (UserId) → `auth.Users` ON DELETE CASCADE

#### `auth.UserSecurityTokens`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| UserId | uniqueidentifier | no |  |
| Purpose | nvarchar(32) | no |  |
| TokenHash | char(64) | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| ExpiresAtUtc | datetimeoffset | no |  |
| ConsumedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_UserSecurityTokens` PK (Id); `IX_UserSecurityTokens_TokenHash` UNIQUE (TokenHash); `IX_UserSecurityTokens_UserId_Purpose_ConsumedAtUtc` INDEX (UserId, Purpose, ConsumedAtUtc)

Foreign keys: (UserId) → `auth.Users` ON DELETE CASCADE

#### `auth.Users`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| FullName | nvarchar(100) | no |  |
| Email | nvarchar(254) | no |  |
| NormalizedEmail | nvarchar(254) | no |  |
| MobileNumber | varchar(16) | no |  |
| EmailConfirmed | bit | no |  |
| EmailConfirmedAtUtc | datetimeoffset | yes |  |
| MobileConfirmed | bit | no |  |
| PasswordHash | varchar(512) | no |  |
| PasswordChangedAtUtc | datetimeoffset | no |  |
| SecurityStamp | varchar(64) | no |  |
| Status | nvarchar(32) | no |  |
| AccessFailedCount | int | no |  |
| LockoutEndUtc | datetimeoffset | yes |  |
| LastLoginAtUtc | datetimeoffset | yes |  |
| RowVersion | rowversion | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Users` PK (Id); `IX_Users_MobileNumber` UNIQUE (MobileNumber); `IX_Users_NormalizedEmail` UNIQUE (NormalizedEmail)

Checks: `CK_Users_AccessFailedCount` ([AccessFailedCount]>=(0)); `CK_Users_MobileNumber_E164` ([MobileNumber] like '+%')

#### `catalog.AttributeDefinitions`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| Code | varchar(64) | no |  |
| Name | nvarchar(100) | no |  |
| Group | nvarchar(64) | yes |  |
| DataType | nvarchar(32) | no |  |
| Unit | nvarchar(32) | yes |  |
| AllowedValuesJson | nvarchar(max) | yes |  |
| IsFilterable | bit | no |  |
| IsVisibleOnProductPage | bit | no |  |
| DisplayOrder | int | no |  |
| IsActive | bit | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_AttributeDefinitions` PK (Id); `IX_AttributeDefinitions_Code` UNIQUE (Code)

#### `catalog.Categories`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| ParentCategoryId | uniqueidentifier | yes |  |
| Name | nvarchar(120) | no |  |
| Slug | varchar(140) | no |  |
| Description | nvarchar(2000) | yes |  |
| ImageUrl | nvarchar(1024) | yes |  |
| BannerImageUrl | nvarchar(1024) | yes |  |
| DisplayOrder | int | no |  |
| IsVisible | bit | no |  |
| IsActive | bit | no |  |
| ShowInNavigation | bit | no |  |
| SeoTitle | nvarchar(160) | yes |  |
| SeoDescription | nvarchar(320) | yes |  |
| SeoKeywords | nvarchar(512) | yes |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Categories` PK (Id); `IX_Categories_IsActive_IsVisible_ShowInNavigation_DisplayOrder` INDEX (IsActive, IsVisible, ShowInNavigation, DisplayOrder); `IX_Categories_ParentCategoryId_DisplayOrder` INDEX (ParentCategoryId, DisplayOrder); `IX_Categories_Slug` UNIQUE (Slug)

Foreign keys: (ParentCategoryId) → `catalog.Categories` ON DELETE NO ACTION

Checks: `CK_Categories_NotOwnParent` ([ParentCategoryId] IS NULL OR [ParentCategoryId]<>[Id])

#### `catalog.CategoryAttributeDefinitions`

| Column | Type | Nullable | Default |
|---|---|---|---|
| CategoryId | uniqueidentifier | no |  |
| AttributeDefinitionId | uniqueidentifier | no |  |
| IsRequired | bit | no |  |
| DisplayOrder | int | no |  |

Indexes: `PK_CategoryAttributeDefinitions` PK (CategoryId, AttributeDefinitionId); `IX_CategoryAttributeDefinitions_AttributeDefinitionId` INDEX (AttributeDefinitionId)

Foreign keys: (CategoryId) → `catalog.Categories` ON DELETE CASCADE; (AttributeDefinitionId) → `catalog.AttributeDefinitions` ON DELETE CASCADE

#### `catalog.Inventory`

| Column | Type | Nullable | Default |
|---|---|---|---|
| VariantId | uniqueidentifier | no |  |
| QuantityOnHand | int | no |  |
| QuantityReserved | int | no |  |
| LowStockThreshold | int | no |  |
| TrackInventory | bit | no |  |
| UpdatedAtUtc | datetimeoffset | no |  |
| RowVersion | rowversion | no |  |

Indexes: `PK_Inventory` PK (VariantId)

Foreign keys: (VariantId) → `catalog.ProductVariants` ON DELETE CASCADE

Checks: `CK_Inventory_LowStock` ([LowStockThreshold]>=(0)); `CK_Inventory_OnHand` ([QuantityOnHand]>=(0)); `CK_Inventory_Reserved` ([QuantityReserved]>=(0) AND [QuantityReserved]<=[QuantityOnHand])

#### `catalog.PriceHistory`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| VariantId | uniqueidentifier | no |  |
| OldBasePrice | decimal(18,2) | no |  |
| NewBasePrice | decimal(18,2) | no |  |
| OldSellingPrice | decimal(18,2) | no |  |
| NewSellingPrice | decimal(18,2) | no |  |
| OldDiscountPrice | decimal(18,2) | yes |  |
| NewDiscountPrice | decimal(18,2) | yes |  |
| PriceVersion | int | no |  |
| ChangedByUserId | uniqueidentifier | yes |  |
| Reason | nvarchar(500) | yes |  |
| ChangedAtUtc | datetimeoffset | no |  |

Indexes: `PK_PriceHistory` PK (Id); `IX_PriceHistory_VariantId_ChangedAtUtc` INDEX (VariantId, ChangedAtUtc)

Foreign keys: (VariantId) → `catalog.ProductVariants` ON DELETE NO ACTION

#### `catalog.ProductAttributes`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| ProductId | uniqueidentifier | no |  |
| AttributeDefinitionId | uniqueidentifier | no |  |
| Value | nvarchar(4000) | no |  |

Indexes: `PK_ProductAttributes` PK (Id); `IX_ProductAttributes_AttributeDefinitionId` INDEX (AttributeDefinitionId); `IX_ProductAttributes_ProductId_AttributeDefinitionId` UNIQUE (ProductId, AttributeDefinitionId)

Foreign keys: (AttributeDefinitionId) → `catalog.AttributeDefinitions` ON DELETE NO ACTION; (ProductId) → `catalog.Products` ON DELETE CASCADE

#### `catalog.ProductImages`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| ProductId | uniqueidentifier | no |  |
| VariantId | uniqueidentifier | yes |  |
| Url | nvarchar(1024) | no |  |
| AltText | nvarchar(256) | no |  |
| Width | int | no |  |
| Height | int | no |  |
| DisplayOrder | int | no |  |
| IsPrimary | bit | no |  |
| CreatedAtUtc | datetimeoffset | no |  |

Indexes: `PK_ProductImages` PK (Id); `IX_ProductImages_ProductId_DisplayOrder` INDEX (ProductId, DisplayOrder); `IX_ProductImages_VariantId` INDEX (VariantId)

Foreign keys: (ProductId) → `catalog.Products` ON DELETE CASCADE; (VariantId) → `catalog.ProductVariants` ON DELETE NO ACTION

#### `catalog.ProductVariants`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| ProductId | uniqueidentifier | no |  |
| Sku | varchar(64) | no |  |
| Name | nvarchar(100) | no |  |
| NetWeightGrams | int | yes |  |
| PackageSize | nvarchar(100) | yes |  |
| BasePrice | decimal(18,2) | no |  |
| SellingPrice | decimal(18,2) | no |  |
| DiscountPrice | decimal(18,2) | yes |  |
| Currency | char(3) | no |  |
| IsDefault | bit | no |  |
| IsActive | bit | no |  |
| DisplayOrder | int | no |  |
| PriceVersion | int | no |  |
| RowVersion | rowversion | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_ProductVariants` PK (Id); `IX_ProductVariants_ProductId_DisplayOrder` INDEX (ProductId, DisplayOrder); `IX_ProductVariants_Sku` UNIQUE (Sku); `UX_ProductVariants_OneDefaultPerProduct` UNIQUE (ProductId) WHERE ([IsDefault]=(1))

Foreign keys: (ProductId) → `catalog.Products` ON DELETE CASCADE

Checks: `CK_ProductVariants_Discount_LTE_Selling` ([DiscountPrice] IS NULL OR [DiscountPrice]<=[SellingPrice]); `CK_ProductVariants_NetWeight` ([NetWeightGrams] IS NULL OR [NetWeightGrams]>(0)); `CK_ProductVariants_Prices_NonNegative` ([BasePrice]>=(0) AND [SellingPrice]>=(0) AND ([DiscountPrice] IS NULL OR [DiscountPrice]>=(0))); `CK_ProductVariants_Selling_LTE_Base` ([SellingPrice]<=[BasePrice])

#### `catalog.Products`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| CategoryId | uniqueidentifier | no |  |
| SubcategoryId | uniqueidentifier | yes |  |
| TaxClassId | uniqueidentifier | yes |  |
| Name | nvarchar(200) | no |  |
| Slug | varchar(220) | no |  |
| ShortDescription | nvarchar(500) | yes |  |
| Description | nvarchar(max) | yes |  |
| Status | nvarchar(32) | no |  |
| IsFeatured | bit | no |  |
| IsBestseller | bit | no |  |
| IsNewArrival | bit | no |  |
| PublishedAtUtc | datetimeoffset | yes |  |
| SeoTitle | nvarchar(160) | yes |  |
| SeoDescription | nvarchar(320) | yes |  |
| SeoKeywords | nvarchar(512) | yes |  |
| RowVersion | rowversion | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Products` PK (Id); `IX_Products_CategoryId_Status_PublishedAtUtc` INDEX (CategoryId, Status, PublishedAtUtc); `IX_Products_Slug` UNIQUE (Slug); `IX_Products_Status_IsBestseller` INDEX (Status, IsBestseller); `IX_Products_Status_IsFeatured` INDEX (Status, IsFeatured); `IX_Products_Status_IsNewArrival_PublishedAtUtc` INDEX (Status, IsNewArrival, PublishedAtUtc); `IX_Products_SubcategoryId_Status` INDEX (SubcategoryId, Status); `IX_Products_TaxClassId` INDEX (TaxClassId)

Foreign keys: (CategoryId) → `catalog.Categories` ON DELETE NO ACTION; (SubcategoryId) → `catalog.Categories` ON DELETE NO ACTION; (TaxClassId) → `catalog.TaxClasses` ON DELETE NO ACTION

#### `catalog.TaxClasses`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| Code | varchar(32) | no |  |
| Name | nvarchar(100) | no |  |
| HsnCode | varchar(16) | yes |  |
| RatePercent | decimal(5,2) | no |  |
| PricesIncludeTax | bit | no |  |
| IsActive | bit | no |  |

Indexes: `PK_TaxClasses` PK (Id); `IX_TaxClasses_Code` UNIQUE (Code)

Checks: `CK_TaxClasses_Rate` ([RatePercent]>=(0) AND [RatePercent]<=(100))

#### `sales.Addresses`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| UserId | uniqueidentifier | no |  |
| Label | nvarchar(32) | no |  |
| FullName | nvarchar(100) | no |  |
| MobileNumber | varchar(16) | no |  |
| Line1 | nvarchar(200) | no |  |
| Line2 | nvarchar(200) | yes |  |
| Landmark | nvarchar(120) | yes |  |
| City | nvarchar(100) | no |  |
| State | nvarchar(100) | no |  |
| PostalCode | varchar(10) | no |  |
| CountryCode | char(2) | no |  |
| IsDefault | bit | no |  |
| IsDeleted | bit | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Addresses` PK (Id); `IX_Addresses_UserId_IsDeleted_IsDefault` INDEX (UserId, IsDeleted, IsDefault)

Foreign keys: (UserId) → `auth.Users` ON DELETE CASCADE

#### `sales.CartItems`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| CartId | uniqueidentifier | no |  |
| VariantId | uniqueidentifier | no |  |
| Quantity | int | no |  |
| LastSeenUnitPrice | decimal(18,2) | no |  |
| LastSeenPriceVersion | int | no |  |
| AddedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | no |  |

Indexes: `PK_CartItems` PK (Id); `IX_CartItems_CartId_VariantId` UNIQUE (CartId, VariantId); `IX_CartItems_VariantId` INDEX (VariantId)

Foreign keys: (CartId) → `sales.Carts` ON DELETE CASCADE; (VariantId) → `catalog.ProductVariants` ON DELETE NO ACTION

Checks: `CK_CartItems_Quantity` ([Quantity]>(0) AND [Quantity]<=(100))

#### `sales.Carts`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| UserId | uniqueidentifier | yes |  |
| GuestId | uniqueidentifier | yes |  |
| CouponId | uniqueidentifier | yes |  |
| ExpiresAtUtc | datetimeoffset | yes |  |
| RowVersion | rowversion | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Carts` PK (Id); `IX_Carts_CouponId` INDEX (CouponId); `IX_Carts_ExpiresAtUtc` INDEX (ExpiresAtUtc); `IX_Carts_GuestId` UNIQUE (GuestId) WHERE ([GuestId] IS NOT NULL); `IX_Carts_UserId` UNIQUE (UserId) WHERE ([UserId] IS NOT NULL)

Foreign keys: (UserId) → `auth.Users` ON DELETE CASCADE; (CouponId) → `marketing.Coupons` ON DELETE SET NULL

Checks: `CK_Carts_Owner` ([UserId] IS NOT NULL OR [GuestId] IS NOT NULL)

#### `sales.OrderItems`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| OrderId | uniqueidentifier | no |  |
| ProductId | uniqueidentifier | no |  |
| VariantId | uniqueidentifier | no |  |
| ProductName | nvarchar(200) | no |  |
| VariantName | nvarchar(100) | no |  |
| Sku | varchar(64) | no |  |
| ImageUrl | nvarchar(1024) | yes |  |
| UnitBasePrice | decimal(18,2) | no |  |
| UnitPrice | decimal(18,2) | no |  |
| Quantity | int | no |  |
| TaxRatePercent | decimal(5,2) | no |  |
| TaxAmount | decimal(18,2) | no |  |
| DiscountAmount | decimal(18,2) | no |  |
| LineTotal | decimal(18,2) | no |  |
| PriceVersion | int | no |  |

Indexes: `PK_OrderItems` PK (Id); `IX_OrderItems_OrderId` INDEX (OrderId); `IX_OrderItems_ProductId` INDEX (ProductId); `IX_OrderItems_VariantId` INDEX (VariantId)

Foreign keys: (VariantId) → `catalog.ProductVariants` ON DELETE NO ACTION; (ProductId) → `catalog.Products` ON DELETE NO ACTION; (OrderId) → `sales.Orders` ON DELETE CASCADE

Checks: `CK_OrderItems_Amounts` ([UnitPrice]>=(0) AND [LineTotal]>=(0) AND [TaxAmount]>=(0) AND [DiscountAmount]>=(0)); `CK_OrderItems_Quantity` ([Quantity]>(0))

#### `sales.OrderStatusHistory`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| OrderId | uniqueidentifier | no |  |
| FromStatus | nvarchar(32) | yes |  |
| ToStatus | nvarchar(32) | no |  |
| ChangedByUserId | uniqueidentifier | yes |  |
| Note | nvarchar(500) | yes |  |
| ChangedAtUtc | datetimeoffset | no |  |

Indexes: `PK_OrderStatusHistory` PK (Id); `IX_OrderStatusHistory_OrderId_ChangedAtUtc` INDEX (OrderId, ChangedAtUtc)

Foreign keys: (OrderId) → `sales.Orders` ON DELETE CASCADE

#### `sales.Orders`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| OrderNumber | varchar(32) | no |  |
| UserId | uniqueidentifier | no |  |
| Status | nvarchar(32) | no |  |
| PaymentStatus | nvarchar(32) | no |  |
| Currency | char(3) | no |  |
| Subtotal | decimal(18,2) | no |  |
| DiscountTotal | decimal(18,2) | no |  |
| TaxTotal | decimal(18,2) | no |  |
| ShippingTotal | decimal(18,2) | no |  |
| GrandTotal | decimal(18,2) | no |  |
| CouponId | uniqueidentifier | yes |  |
| CouponCode | varchar(32) | yes |  |
| CustomerName | nvarchar(100) | no |  |
| CustomerEmail | nvarchar(254) | no |  |
| CustomerMobile | varchar(16) | no |  |
| ShipTo_FullName | nvarchar(100) | no |  |
| ShipTo_MobileNumber | varchar(16) | no |  |
| ShipTo_Line1 | nvarchar(200) | no |  |
| ShipTo_Line2 | nvarchar(200) | yes |  |
| ShipTo_Landmark | nvarchar(120) | yes |  |
| ShipTo_City | nvarchar(100) | no |  |
| ShipTo_State | nvarchar(100) | no |  |
| ShipTo_PostalCode | varchar(10) | no |  |
| ShipTo_CountryCode | char(2) | no |  |
| CustomerNote | nvarchar(500) | yes |  |
| IdempotencyKey | varchar(64) | no |  |
| PlacedAtUtc | datetimeoffset | no |  |
| PaidAtUtc | datetimeoffset | yes |  |
| CancelledAtUtc | datetimeoffset | yes |  |
| CancellationReason | nvarchar(500) | yes |  |
| Carrier | nvarchar(64) | yes |  |
| TrackingNumber | nvarchar(64) | yes |  |
| TrackingUrl | nvarchar(1024) | yes |  |
| EstimatedDeliveryDate | date | yes |  |
| DeliveredAtUtc | datetimeoffset | yes |  |
| RowVersion | rowversion | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Orders` PK (Id); `IX_Orders_CouponId` INDEX (CouponId); `IX_Orders_OrderNumber` UNIQUE (OrderNumber); `IX_Orders_PaymentStatus_PlacedAtUtc` INDEX (PaymentStatus, PlacedAtUtc); `IX_Orders_Status_PlacedAtUtc` INDEX (Status, PlacedAtUtc); `IX_Orders_UserId_IdempotencyKey` UNIQUE (UserId, IdempotencyKey); `IX_Orders_UserId_PlacedAtUtc` INDEX (UserId, PlacedAtUtc)

Foreign keys: (UserId) → `auth.Users` ON DELETE NO ACTION; (CouponId) → `marketing.Coupons` ON DELETE NO ACTION

Checks: `CK_Orders_Amounts_NonNegative` ([Subtotal]>=(0) AND [DiscountTotal]>=(0) AND [TaxTotal]>=(0) AND [ShippingTotal]>=(0) AND [GrandTotal]>=(0))

#### `sales.WishlistItems`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| WishlistId | uniqueidentifier | no |  |
| ProductId | uniqueidentifier | no |  |
| VariantId | uniqueidentifier | yes |  |
| AddedAtUtc | datetimeoffset | no |  |

Indexes: `PK_WishlistItems` PK (Id); `IX_WishlistItems_ProductId` INDEX (ProductId); `IX_WishlistItems_VariantId` INDEX (VariantId); `IX_WishlistItems_WishlistId_ProductId` UNIQUE (WishlistId, ProductId)

Foreign keys: (ProductId) → `catalog.Products` ON DELETE NO ACTION; (VariantId) → `catalog.ProductVariants` ON DELETE NO ACTION; (WishlistId) → `sales.Wishlists` ON DELETE CASCADE

#### `sales.Wishlists`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| UserId | uniqueidentifier | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Wishlists` PK (Id); `IX_Wishlists_UserId` UNIQUE (UserId)

Foreign keys: (UserId) → `auth.Users` ON DELETE CASCADE

#### `payments.PaymentTransactions`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| PaymentId | uniqueidentifier | no |  |
| Type | nvarchar(32) | no |  |
| ProviderEventId | varchar(128) | yes |  |
| EventName | varchar(64) | yes |  |
| ProviderPaymentId | varchar(64) | yes |  |
| Amount | decimal(18,2) | yes |  |
| Status | nvarchar(32) | yes |  |
| SignatureVerified | bit | no |  |
| RawPayload | nvarchar(max) | yes |  |
| ReceivedAtUtc | datetimeoffset | no |  |
| ProcessedAtUtc | datetimeoffset | yes |  |
| ProcessingError | nvarchar(1000) | yes |  |

Indexes: `PK_PaymentTransactions` PK (Id); `IX_PaymentTransactions_PaymentId_ReceivedAtUtc` INDEX (PaymentId, ReceivedAtUtc); `IX_PaymentTransactions_ProviderEventId` UNIQUE (ProviderEventId) WHERE ([ProviderEventId] IS NOT NULL)

Foreign keys: (PaymentId) → `payments.Payments` ON DELETE CASCADE

#### `payments.Payments`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| OrderId | uniqueidentifier | no |  |
| Provider | varchar(32) | no |  |
| ProviderOrderId | varchar(64) | yes |  |
| ProviderPaymentId | varchar(64) | yes |  |
| Amount | decimal(18,2) | no |  |
| Currency | char(3) | no |  |
| Status | nvarchar(32) | no |  |
| AttemptNumber | int | no |  |
| Method | nvarchar(32) | yes |  |
| FailureCode | nvarchar(64) | yes |  |
| FailureReason | nvarchar(500) | yes |  |
| CapturedAtUtc | datetimeoffset | yes |  |
| RowVersion | rowversion | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Payments` PK (Id); `IX_Payments_OrderId_AttemptNumber` UNIQUE (OrderId, AttemptNumber); `IX_Payments_ProviderOrderId` UNIQUE (ProviderOrderId) WHERE ([ProviderOrderId] IS NOT NULL); `IX_Payments_ProviderPaymentId` UNIQUE (ProviderPaymentId) WHERE ([ProviderPaymentId] IS NOT NULL); `IX_Payments_Status_CreatedAtUtc` INDEX (Status, CreatedAtUtc)

Foreign keys: (OrderId) → `sales.Orders` ON DELETE NO ACTION

Checks: `CK_Payments_Amount` ([Amount]>(0)); `CK_Payments_Attempt` ([AttemptNumber]>=(1))

#### `payments.Refunds`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| PaymentId | uniqueidentifier | no |  |
| OrderId | uniqueidentifier | no |  |
| ProviderRefundId | varchar(64) | yes |  |
| Amount | decimal(18,2) | no |  |
| Currency | char(3) | no |  |
| Status | nvarchar(32) | no |  |
| Reason | nvarchar(500) | yes |  |
| RequestedByUserId | uniqueidentifier | yes |  |
| IdempotencyKey | varchar(64) | no |  |
| ProcessedAtUtc | datetimeoffset | yes |  |
| FailureReason | nvarchar(500) | yes |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Refunds` PK (Id); `IX_Refunds_IdempotencyKey` UNIQUE (IdempotencyKey); `IX_Refunds_OrderId` INDEX (OrderId); `IX_Refunds_PaymentId` INDEX (PaymentId); `IX_Refunds_ProviderRefundId` UNIQUE (ProviderRefundId) WHERE ([ProviderRefundId] IS NOT NULL)

Foreign keys: (PaymentId) → `payments.Payments` ON DELETE NO ACTION; (OrderId) → `sales.Orders` ON DELETE NO ACTION

Checks: `CK_Refunds_Amount` ([Amount]>(0))

#### `marketing.Banners`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| Placement | nvarchar(32) | no |  |
| Title | nvarchar(160) | no |  |
| Subtitle | nvarchar(320) | yes |  |
| CallToActionText | nvarchar(60) | yes |  |
| LinkUrl | nvarchar(1024) | yes |  |
| DesktopImageUrl | nvarchar(1024) | no |  |
| MobileImageUrl | nvarchar(1024) | yes |  |
| AltText | nvarchar(256) | no |  |
| CategoryId | uniqueidentifier | yes |  |
| DisplayOrder | int | no |  |
| StartsAtUtc | datetimeoffset | yes |  |
| EndsAtUtc | datetimeoffset | yes |  |
| IsActive | bit | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Banners` PK (Id); `IX_Banners_CategoryId` INDEX (CategoryId); `IX_Banners_Placement_IsActive_DisplayOrder` INDEX (Placement, IsActive, DisplayOrder)

Foreign keys: (CategoryId) → `catalog.Categories` ON DELETE SET NULL

Checks: `CK_Banners_Window` ([StartsAtUtc] IS NULL OR [EndsAtUtc] IS NULL OR [StartsAtUtc]<[EndsAtUtc])

#### `marketing.Coupons`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| Code | varchar(32) | no |  |
| Description | nvarchar(500) | yes |  |
| DiscountType | nvarchar(32) | no |  |
| DiscountValue | decimal(18,2) | no |  |
| MaxDiscountAmount | decimal(18,2) | yes |  |
| MinOrderAmount | decimal(18,2) | yes |  |
| StartsAtUtc | datetimeoffset | yes |  |
| EndsAtUtc | datetimeoffset | yes |  |
| UsageLimit | int | yes |  |
| UsageCount | int | no |  |
| PerUserLimit | int | yes |  |
| IsActive | bit | no |  |
| RowVersion | rowversion | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| UpdatedAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Coupons` PK (Id); `IX_Coupons_Code` UNIQUE (Code); `IX_Coupons_IsActive_EndsAtUtc` INDEX (IsActive, EndsAtUtc)

Checks: `CK_Coupons_Percentage` ([DiscountType]<>'Percentage' OR [DiscountValue]<=(100)); `CK_Coupons_Usage` ([UsageCount]>=(0) AND ([UsageLimit] IS NULL OR [UsageCount]<=[UsageLimit])); `CK_Coupons_Value` ([DiscountValue]>=(0)); `CK_Coupons_Window` ([StartsAtUtc] IS NULL OR [EndsAtUtc] IS NULL OR [StartsAtUtc]<[EndsAtUtc])

#### `platform.AuditLogs`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | bigint (identity) | no |  |
| UserId | uniqueidentifier | yes |  |
| Action | varchar(100) | no |  |
| EntityType | varchar(100) | yes |  |
| EntityId | varchar(64) | yes |  |
| OldValuesJson | nvarchar(max) | yes |  |
| NewValuesJson | nvarchar(max) | yes |  |
| IpAddress | varchar(64) | yes |  |
| UserAgent | nvarchar(512) | yes |  |
| CorrelationId | varchar(64) | yes |  |
| OccurredAtUtc | datetimeoffset | no |  |

Indexes: `PK_AuditLogs` PK (Id); `IX_AuditLogs_Action_OccurredAtUtc` INDEX (Action, OccurredAtUtc); `IX_AuditLogs_EntityType_EntityId` INDEX (EntityType, EntityId); `IX_AuditLogs_UserId_OccurredAtUtc` INDEX (UserId, OccurredAtUtc)

#### `platform.Notifications`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| UserId | uniqueidentifier | no |  |
| Type | varchar(64) | no |  |
| Title | nvarchar(160) | no |  |
| Message | nvarchar(1000) | no |  |
| LinkUrl | nvarchar(1024) | yes |  |
| DataJson | nvarchar(max) | yes |  |
| IsRead | bit | no |  |
| CreatedAtUtc | datetimeoffset | no |  |
| ReadAtUtc | datetimeoffset | yes |  |

Indexes: `PK_Notifications` PK (Id); `IX_Notifications_UserId_IsRead_CreatedAtUtc` INDEX (UserId, IsRead, CreatedAtUtc)

Foreign keys: (UserId) → `auth.Users` ON DELETE CASCADE

#### `platform.OutboxMessages`

| Column | Type | Nullable | Default |
|---|---|---|---|
| Id | uniqueidentifier | no |  |
| Type | varchar(200) | no |  |
| PayloadJson | nvarchar(max) | no |  |
| CorrelationId | varchar(64) | yes |  |
| OccurredAtUtc | datetimeoffset | no |  |
| ProcessedAtUtc | datetimeoffset | yes |  |
| AttemptCount | int | no |  |
| NextAttemptAtUtc | datetimeoffset | yes |  |
| LastError | nvarchar(2000) | yes |  |

Indexes: `PK_OutboxMessages` PK (Id); `IX_OutboxMessages_Pending` INDEX (NextAttemptAtUtc, OccurredAtUtc) WHERE ([ProcessedAtUtc] IS NULL)
