IF OBJECT_ID(N'[platform].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'platform') IS NULL EXEC(N'CREATE SCHEMA [platform];');
    CREATE TABLE [platform].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    IF SCHEMA_ID(N'sales') IS NULL EXEC(N'CREATE SCHEMA [sales];');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    IF SCHEMA_ID(N'catalog') IS NULL EXEC(N'CREATE SCHEMA [catalog];');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    IF SCHEMA_ID(N'platform') IS NULL EXEC(N'CREATE SCHEMA [platform];');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    IF SCHEMA_ID(N'marketing') IS NULL EXEC(N'CREATE SCHEMA [marketing];');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    IF SCHEMA_ID(N'payments') IS NULL EXEC(N'CREATE SCHEMA [payments];');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    IF SCHEMA_ID(N'auth') IS NULL EXEC(N'CREATE SCHEMA [auth];');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[AttributeDefinitions] (
        [Id] uniqueidentifier NOT NULL,
        [Code] varchar(64) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Group] nvarchar(64) NULL,
        [DataType] nvarchar(32) NOT NULL,
        [Unit] nvarchar(32) NULL,
        [AllowedValuesJson] nvarchar(max) NULL,
        [IsFilterable] bit NOT NULL,
        [IsVisibleOnProductPage] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_AttributeDefinitions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [platform].[AuditLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NULL,
        [Action] varchar(100) NOT NULL,
        [EntityType] varchar(100) NULL,
        [EntityId] varchar(64) NULL,
        [OldValuesJson] nvarchar(max) NULL,
        [NewValuesJson] nvarchar(max) NULL,
        [IpAddress] varchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        [CorrelationId] varchar(64) NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[Categories] (
        [Id] uniqueidentifier NOT NULL,
        [ParentCategoryId] uniqueidentifier NULL,
        [Name] nvarchar(120) NOT NULL,
        [Slug] varchar(140) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [ImageUrl] nvarchar(1024) NULL,
        [BannerImageUrl] nvarchar(1024) NULL,
        [DisplayOrder] int NOT NULL,
        [IsVisible] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [ShowInNavigation] bit NOT NULL,
        [SeoTitle] nvarchar(160) NULL,
        [SeoDescription] nvarchar(320) NULL,
        [SeoKeywords] nvarchar(512) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Categories_NotOwnParent] CHECK ([ParentCategoryId] IS NULL OR [ParentCategoryId] <> [Id]),
        CONSTRAINT [FK_Categories_Categories_ParentCategoryId] FOREIGN KEY ([ParentCategoryId]) REFERENCES [catalog].[Categories] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [marketing].[Coupons] (
        [Id] uniqueidentifier NOT NULL,
        [Code] varchar(32) NOT NULL,
        [Description] nvarchar(500) NULL,
        [DiscountType] nvarchar(32) NOT NULL,
        [DiscountValue] decimal(18,2) NOT NULL,
        [MaxDiscountAmount] decimal(18,2) NULL,
        [MinOrderAmount] decimal(18,2) NULL,
        [StartsAtUtc] datetimeoffset NULL,
        [EndsAtUtc] datetimeoffset NULL,
        [UsageLimit] int NULL,
        [UsageCount] int NOT NULL,
        [PerUserLimit] int NULL,
        [IsActive] bit NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Coupons] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Coupons_Percentage] CHECK ([DiscountType] <> 'Percentage' OR [DiscountValue] <= 100),
        CONSTRAINT [CK_Coupons_Usage] CHECK ([UsageCount] >= 0 AND ([UsageLimit] IS NULL OR [UsageCount] <= [UsageLimit])),
        CONSTRAINT [CK_Coupons_Value] CHECK ([DiscountValue] >= 0),
        CONSTRAINT [CK_Coupons_Window] CHECK ([StartsAtUtc] IS NULL OR [EndsAtUtc] IS NULL OR [StartsAtUtc] < [EndsAtUtc])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [platform].[OutboxMessages] (
        [Id] uniqueidentifier NOT NULL,
        [Type] varchar(200) NOT NULL,
        [PayloadJson] nvarchar(max) NOT NULL,
        [CorrelationId] varchar(64) NULL,
        [OccurredAtUtc] datetimeoffset NOT NULL,
        [ProcessedAtUtc] datetimeoffset NULL,
        [AttemptCount] int NOT NULL,
        [NextAttemptAtUtc] datetimeoffset NULL,
        [LastError] nvarchar(2000) NULL,
        CONSTRAINT [PK_OutboxMessages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [auth].[Roles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(64) NOT NULL,
        [NormalizedName] nvarchar(64) NOT NULL,
        [Description] nvarchar(256) NOT NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[TaxClasses] (
        [Id] uniqueidentifier NOT NULL,
        [Code] varchar(32) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [HsnCode] varchar(16) NULL,
        [RatePercent] decimal(5,2) NOT NULL,
        [PricesIncludeTax] bit NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_TaxClasses] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TaxClasses_Rate] CHECK ([RatePercent] >= 0 AND [RatePercent] <= 100)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [auth].[Users] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [NormalizedEmail] nvarchar(254) NOT NULL,
        [MobileNumber] varchar(16) NOT NULL,
        [EmailConfirmed] bit NOT NULL,
        [EmailConfirmedAtUtc] datetimeoffset NULL,
        [MobileConfirmed] bit NOT NULL,
        [PasswordHash] varchar(512) NOT NULL,
        [PasswordChangedAtUtc] datetimeoffset NOT NULL,
        [SecurityStamp] varchar(64) NOT NULL,
        [Status] nvarchar(32) NOT NULL,
        [AccessFailedCount] int NOT NULL,
        [LockoutEndUtc] datetimeoffset NULL,
        [LastLoginAtUtc] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Users_AccessFailedCount] CHECK ([AccessFailedCount] >= 0),
        CONSTRAINT [CK_Users_MobileNumber_E164] CHECK ([MobileNumber] LIKE '+%')
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [marketing].[Banners] (
        [Id] uniqueidentifier NOT NULL,
        [Placement] nvarchar(32) NOT NULL,
        [Title] nvarchar(160) NOT NULL,
        [Subtitle] nvarchar(320) NULL,
        [CallToActionText] nvarchar(60) NULL,
        [LinkUrl] nvarchar(1024) NULL,
        [DesktopImageUrl] nvarchar(1024) NOT NULL,
        [MobileImageUrl] nvarchar(1024) NULL,
        [AltText] nvarchar(256) NOT NULL,
        [CategoryId] uniqueidentifier NULL,
        [DisplayOrder] int NOT NULL,
        [StartsAtUtc] datetimeoffset NULL,
        [EndsAtUtc] datetimeoffset NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Banners] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Banners_Window] CHECK ([StartsAtUtc] IS NULL OR [EndsAtUtc] IS NULL OR [StartsAtUtc] < [EndsAtUtc]),
        CONSTRAINT [FK_Banners_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [catalog].[Categories] ([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[CategoryAttributeDefinitions] (
        [CategoryId] uniqueidentifier NOT NULL,
        [AttributeDefinitionId] uniqueidentifier NOT NULL,
        [IsRequired] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_CategoryAttributeDefinitions] PRIMARY KEY ([CategoryId], [AttributeDefinitionId]),
        CONSTRAINT [FK_CategoryAttributeDefinitions_AttributeDefinitions_AttributeDefinitionId] FOREIGN KEY ([AttributeDefinitionId]) REFERENCES [catalog].[AttributeDefinitions] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CategoryAttributeDefinitions_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [catalog].[Categories] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[Products] (
        [Id] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [SubcategoryId] uniqueidentifier NULL,
        [TaxClassId] uniqueidentifier NULL,
        [Name] nvarchar(200) NOT NULL,
        [Slug] varchar(220) NOT NULL,
        [ShortDescription] nvarchar(500) NULL,
        [Description] nvarchar(max) NULL,
        [Status] nvarchar(32) NOT NULL,
        [IsFeatured] bit NOT NULL,
        [IsBestseller] bit NOT NULL,
        [IsNewArrival] bit NOT NULL,
        [PublishedAtUtc] datetimeoffset NULL,
        [SeoTitle] nvarchar(160) NULL,
        [SeoDescription] nvarchar(320) NULL,
        [SeoKeywords] nvarchar(512) NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Products] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Products_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [catalog].[Categories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Products_Categories_SubcategoryId] FOREIGN KEY ([SubcategoryId]) REFERENCES [catalog].[Categories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Products_TaxClasses_TaxClassId] FOREIGN KEY ([TaxClassId]) REFERENCES [catalog].[TaxClasses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [sales].[Addresses] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Label] nvarchar(32) NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [MobileNumber] varchar(16) NOT NULL,
        [Line1] nvarchar(200) NOT NULL,
        [Line2] nvarchar(200) NULL,
        [Landmark] nvarchar(120) NULL,
        [City] nvarchar(100) NOT NULL,
        [State] nvarchar(100) NOT NULL,
        [PostalCode] varchar(10) NOT NULL,
        [CountryCode] char(2) NOT NULL,
        [IsDefault] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Addresses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Addresses_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [sales].[Carts] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NULL,
        [GuestId] uniqueidentifier NULL,
        [CouponId] uniqueidentifier NULL,
        [ExpiresAtUtc] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Carts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Carts_Owner] CHECK ([UserId] IS NOT NULL OR [GuestId] IS NOT NULL),
        CONSTRAINT [FK_Carts_Coupons_CouponId] FOREIGN KEY ([CouponId]) REFERENCES [marketing].[Coupons] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_Carts_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [platform].[Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Type] varchar(64) NOT NULL,
        [Title] nvarchar(160) NOT NULL,
        [Message] nvarchar(1000) NOT NULL,
        [LinkUrl] nvarchar(1024) NULL,
        [DataJson] nvarchar(max) NULL,
        [IsRead] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [ReadAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [sales].[Orders] (
        [Id] uniqueidentifier NOT NULL,
        [OrderNumber] varchar(32) NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Status] nvarchar(32) NOT NULL,
        [PaymentStatus] nvarchar(32) NOT NULL,
        [Currency] char(3) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [DiscountTotal] decimal(18,2) NOT NULL,
        [TaxTotal] decimal(18,2) NOT NULL,
        [ShippingTotal] decimal(18,2) NOT NULL,
        [GrandTotal] decimal(18,2) NOT NULL,
        [CouponId] uniqueidentifier NULL,
        [CouponCode] varchar(32) NULL,
        [CustomerName] nvarchar(100) NOT NULL,
        [CustomerEmail] nvarchar(254) NOT NULL,
        [CustomerMobile] varchar(16) NOT NULL,
        [ShipTo_FullName] nvarchar(100) NOT NULL,
        [ShipTo_MobileNumber] varchar(16) NOT NULL,
        [ShipTo_Line1] nvarchar(200) NOT NULL,
        [ShipTo_Line2] nvarchar(200) NULL,
        [ShipTo_Landmark] nvarchar(120) NULL,
        [ShipTo_City] nvarchar(100) NOT NULL,
        [ShipTo_State] nvarchar(100) NOT NULL,
        [ShipTo_PostalCode] varchar(10) NOT NULL,
        [ShipTo_CountryCode] char(2) NOT NULL,
        [CustomerNote] nvarchar(500) NULL,
        [IdempotencyKey] varchar(64) NOT NULL,
        [PlacedAtUtc] datetimeoffset NOT NULL,
        [PaidAtUtc] datetimeoffset NULL,
        [CancelledAtUtc] datetimeoffset NULL,
        [CancellationReason] nvarchar(500) NULL,
        [Carrier] nvarchar(64) NULL,
        [TrackingNumber] nvarchar(64) NULL,
        [TrackingUrl] nvarchar(1024) NULL,
        [EstimatedDeliveryDate] date NULL,
        [DeliveredAtUtc] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Orders_Amounts_NonNegative] CHECK ([Subtotal] >= 0 AND [DiscountTotal] >= 0 AND [TaxTotal] >= 0 AND [ShippingTotal] >= 0 AND [GrandTotal] >= 0),
        CONSTRAINT [FK_Orders_Coupons_CouponId] FOREIGN KEY ([CouponId]) REFERENCES [marketing].[Coupons] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Orders_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [auth].[RefreshTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TokenHash] char(64) NOT NULL,
        [FamilyId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [ExpiresAtUtc] datetimeoffset NOT NULL,
        [FamilyExpiresAtUtc] datetimeoffset NOT NULL,
        [CreatedByIp] varchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        [RevokedAtUtc] datetimeoffset NULL,
        [RevokedByIp] varchar(64) NULL,
        [RevocationReason] varchar(32) NULL,
        [ReplacedByTokenId] uniqueidentifier NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [auth].[UserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        [AssignedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_UserRoles_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [auth].[Roles] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UserRoles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [auth].[UserSecurityTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Purpose] nvarchar(32) NOT NULL,
        [TokenHash] char(64) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [ExpiresAtUtc] datetimeoffset NOT NULL,
        [ConsumedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_UserSecurityTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserSecurityTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [sales].[Wishlists] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Wishlists] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Wishlists_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[ProductAttributes] (
        [Id] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [AttributeDefinitionId] uniqueidentifier NOT NULL,
        [Value] nvarchar(4000) NOT NULL,
        CONSTRAINT [PK_ProductAttributes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductAttributes_AttributeDefinitions_AttributeDefinitionId] FOREIGN KEY ([AttributeDefinitionId]) REFERENCES [catalog].[AttributeDefinitions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductAttributes_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [catalog].[Products] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[ProductVariants] (
        [Id] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Sku] varchar(64) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [NetWeightGrams] int NULL,
        [PackageSize] nvarchar(100) NULL,
        [BasePrice] decimal(18,2) NOT NULL,
        [SellingPrice] decimal(18,2) NOT NULL,
        [DiscountPrice] decimal(18,2) NULL,
        [Currency] char(3) NOT NULL,
        [IsDefault] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [DisplayOrder] int NOT NULL,
        [PriceVersion] int NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_ProductVariants] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ProductVariants_Discount_LTE_Selling] CHECK ([DiscountPrice] IS NULL OR [DiscountPrice] <= [SellingPrice]),
        CONSTRAINT [CK_ProductVariants_NetWeight] CHECK ([NetWeightGrams] IS NULL OR [NetWeightGrams] > 0),
        CONSTRAINT [CK_ProductVariants_Prices_NonNegative] CHECK ([BasePrice] >= 0 AND [SellingPrice] >= 0 AND ([DiscountPrice] IS NULL OR [DiscountPrice] >= 0)),
        CONSTRAINT [CK_ProductVariants_Selling_LTE_Base] CHECK ([SellingPrice] <= [BasePrice]),
        CONSTRAINT [FK_ProductVariants_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [catalog].[Products] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [sales].[OrderStatusHistory] (
        [Id] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NOT NULL,
        [FromStatus] nvarchar(32) NULL,
        [ToStatus] nvarchar(32) NOT NULL,
        [ChangedByUserId] uniqueidentifier NULL,
        [Note] nvarchar(500) NULL,
        [ChangedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_OrderStatusHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderStatusHistory_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [sales].[Orders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [payments].[Payments] (
        [Id] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NOT NULL,
        [Provider] varchar(32) NOT NULL,
        [ProviderOrderId] varchar(64) NULL,
        [ProviderPaymentId] varchar(64) NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] char(3) NOT NULL,
        [Status] nvarchar(32) NOT NULL,
        [AttemptNumber] int NOT NULL,
        [Method] nvarchar(32) NULL,
        [FailureCode] nvarchar(64) NULL,
        [FailureReason] nvarchar(500) NULL,
        [CapturedAtUtc] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Payments_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [CK_Payments_Attempt] CHECK ([AttemptNumber] >= 1),
        CONSTRAINT [FK_Payments_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [sales].[Orders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [sales].[CartItems] (
        [Id] uniqueidentifier NOT NULL,
        [CartId] uniqueidentifier NOT NULL,
        [VariantId] uniqueidentifier NOT NULL,
        [Quantity] int NOT NULL,
        [LastSeenUnitPrice] decimal(18,2) NOT NULL,
        [LastSeenPriceVersion] int NOT NULL,
        [AddedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_CartItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CartItems_Quantity] CHECK ([Quantity] > 0 AND [Quantity] <= 100),
        CONSTRAINT [FK_CartItems_Carts_CartId] FOREIGN KEY ([CartId]) REFERENCES [sales].[Carts] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CartItems_ProductVariants_VariantId] FOREIGN KEY ([VariantId]) REFERENCES [catalog].[ProductVariants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[Inventory] (
        [VariantId] uniqueidentifier NOT NULL,
        [QuantityOnHand] int NOT NULL,
        [QuantityReserved] int NOT NULL,
        [LowStockThreshold] int NOT NULL,
        [TrackInventory] bit NOT NULL,
        [UpdatedAtUtc] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Inventory] PRIMARY KEY ([VariantId]),
        CONSTRAINT [CK_Inventory_LowStock] CHECK ([LowStockThreshold] >= 0),
        CONSTRAINT [CK_Inventory_OnHand] CHECK ([QuantityOnHand] >= 0),
        CONSTRAINT [CK_Inventory_Reserved] CHECK ([QuantityReserved] >= 0 AND [QuantityReserved] <= [QuantityOnHand]),
        CONSTRAINT [FK_Inventory_ProductVariants_VariantId] FOREIGN KEY ([VariantId]) REFERENCES [catalog].[ProductVariants] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [sales].[OrderItems] (
        [Id] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [VariantId] uniqueidentifier NOT NULL,
        [ProductName] nvarchar(200) NOT NULL,
        [VariantName] nvarchar(100) NOT NULL,
        [Sku] varchar(64) NOT NULL,
        [ImageUrl] nvarchar(1024) NULL,
        [UnitBasePrice] decimal(18,2) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [Quantity] int NOT NULL,
        [TaxRatePercent] decimal(5,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        [PriceVersion] int NOT NULL,
        CONSTRAINT [PK_OrderItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OrderItems_Amounts] CHECK ([UnitPrice] >= 0 AND [LineTotal] >= 0 AND [TaxAmount] >= 0 AND [DiscountAmount] >= 0),
        CONSTRAINT [CK_OrderItems_Quantity] CHECK ([Quantity] > 0),
        CONSTRAINT [FK_OrderItems_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [sales].[Orders] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_OrderItems_ProductVariants_VariantId] FOREIGN KEY ([VariantId]) REFERENCES [catalog].[ProductVariants] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrderItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [catalog].[Products] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[PriceHistory] (
        [Id] uniqueidentifier NOT NULL,
        [VariantId] uniqueidentifier NOT NULL,
        [OldBasePrice] decimal(18,2) NOT NULL,
        [NewBasePrice] decimal(18,2) NOT NULL,
        [OldSellingPrice] decimal(18,2) NOT NULL,
        [NewSellingPrice] decimal(18,2) NOT NULL,
        [OldDiscountPrice] decimal(18,2) NULL,
        [NewDiscountPrice] decimal(18,2) NULL,
        [PriceVersion] int NOT NULL,
        [ChangedByUserId] uniqueidentifier NULL,
        [Reason] nvarchar(500) NULL,
        [ChangedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_PriceHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PriceHistory_ProductVariants_VariantId] FOREIGN KEY ([VariantId]) REFERENCES [catalog].[ProductVariants] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [catalog].[ProductImages] (
        [Id] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [VariantId] uniqueidentifier NULL,
        [Url] nvarchar(1024) NOT NULL,
        [AltText] nvarchar(256) NOT NULL,
        [Width] int NOT NULL,
        [Height] int NOT NULL,
        [DisplayOrder] int NOT NULL,
        [IsPrimary] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ProductImages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductImages_ProductVariants_VariantId] FOREIGN KEY ([VariantId]) REFERENCES [catalog].[ProductVariants] ([Id]),
        CONSTRAINT [FK_ProductImages_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [catalog].[Products] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [sales].[WishlistItems] (
        [Id] uniqueidentifier NOT NULL,
        [WishlistId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [VariantId] uniqueidentifier NULL,
        [AddedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_WishlistItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WishlistItems_ProductVariants_VariantId] FOREIGN KEY ([VariantId]) REFERENCES [catalog].[ProductVariants] ([Id]),
        CONSTRAINT [FK_WishlistItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [catalog].[Products] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WishlistItems_Wishlists_WishlistId] FOREIGN KEY ([WishlistId]) REFERENCES [sales].[Wishlists] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [payments].[PaymentTransactions] (
        [Id] uniqueidentifier NOT NULL,
        [PaymentId] uniqueidentifier NOT NULL,
        [Type] nvarchar(32) NOT NULL,
        [ProviderEventId] varchar(128) NULL,
        [EventName] varchar(64) NULL,
        [ProviderPaymentId] varchar(64) NULL,
        [Amount] decimal(18,2) NULL,
        [Status] nvarchar(32) NULL,
        [SignatureVerified] bit NOT NULL,
        [RawPayload] nvarchar(max) NULL,
        [ReceivedAtUtc] datetimeoffset NOT NULL,
        [ProcessedAtUtc] datetimeoffset NULL,
        [ProcessingError] nvarchar(1000) NULL,
        CONSTRAINT [PK_PaymentTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentTransactions_Payments_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [payments].[Payments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE TABLE [payments].[Refunds] (
        [Id] uniqueidentifier NOT NULL,
        [PaymentId] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NOT NULL,
        [ProviderRefundId] varchar(64) NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] char(3) NOT NULL,
        [Status] nvarchar(32) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [RequestedByUserId] uniqueidentifier NULL,
        [IdempotencyKey] varchar(64) NOT NULL,
        [ProcessedAtUtc] datetimeoffset NULL,
        [FailureReason] nvarchar(500) NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [UpdatedAtUtc] datetimeoffset NULL,
        CONSTRAINT [PK_Refunds] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Refunds_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [FK_Refunds_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [sales].[Orders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Refunds_Payments_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [payments].[Payments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[auth].[Roles]'))
        SET IDENTITY_INSERT [auth].[Roles] ON;
    EXEC(N'INSERT INTO [auth].[Roles] ([Id], [Description], [Name], [NormalizedName])
    VALUES (''6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a01'', N''Storefront customer'', N''Customer'', N''CUSTOMER''),
    (''6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a02'', N''Full administrative access'', N''Admin'', N''ADMIN''),
    (''6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a03'', N''Manages categories, products, pricing and banners'', N''CatalogManager'', N''CATALOGMANAGER''),
    (''6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a04'', N''Manages orders, fulfilment and refunds'', N''OrderManager'', N''ORDERMANAGER'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[auth].[Roles]'))
        SET IDENTITY_INSERT [auth].[Roles] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Addresses_UserId_IsDeleted_IsDefault] ON [sales].[Addresses] ([UserId], [IsDeleted], [IsDefault]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AttributeDefinitions_Code] ON [catalog].[AttributeDefinitions] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Action_OccurredAtUtc] ON [platform].[AuditLogs] ([Action], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_EntityType_EntityId] ON [platform].[AuditLogs] ([EntityType], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_UserId_OccurredAtUtc] ON [platform].[AuditLogs] ([UserId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Banners_CategoryId] ON [marketing].[Banners] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Banners_Placement_IsActive_DisplayOrder] ON [marketing].[Banners] ([Placement], [IsActive], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CartItems_CartId_VariantId] ON [sales].[CartItems] ([CartId], [VariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_CartItems_VariantId] ON [sales].[CartItems] ([VariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Carts_CouponId] ON [sales].[Carts] ([CouponId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Carts_ExpiresAtUtc] ON [sales].[Carts] ([ExpiresAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Carts_GuestId] ON [sales].[Carts] ([GuestId]) WHERE [GuestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Carts_UserId] ON [sales].[Carts] ([UserId]) WHERE [UserId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Categories_IsActive_IsVisible_ShowInNavigation_DisplayOrder] ON [catalog].[Categories] ([IsActive], [IsVisible], [ShowInNavigation], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Categories_ParentCategoryId_DisplayOrder] ON [catalog].[Categories] ([ParentCategoryId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Categories_Slug] ON [catalog].[Categories] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_CategoryAttributeDefinitions_AttributeDefinitionId] ON [catalog].[CategoryAttributeDefinitions] ([AttributeDefinitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Coupons_Code] ON [marketing].[Coupons] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Coupons_IsActive_EndsAtUtc] ON [marketing].[Coupons] ([IsActive], [EndsAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Notifications_UserId_IsRead_CreatedAtUtc] ON [platform].[Notifications] ([UserId], [IsRead], [CreatedAtUtc] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_OrderItems_OrderId] ON [sales].[OrderItems] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_OrderItems_ProductId] ON [sales].[OrderItems] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_OrderItems_VariantId] ON [sales].[OrderItems] ([VariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Orders_CouponId] ON [sales].[Orders] ([CouponId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orders_OrderNumber] ON [sales].[Orders] ([OrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Orders_PaymentStatus_PlacedAtUtc] ON [sales].[Orders] ([PaymentStatus], [PlacedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Orders_Status_PlacedAtUtc] ON [sales].[Orders] ([Status], [PlacedAtUtc] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orders_UserId_IdempotencyKey] ON [sales].[Orders] ([UserId], [IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Orders_UserId_PlacedAtUtc] ON [sales].[Orders] ([UserId], [PlacedAtUtc] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_OrderStatusHistory_OrderId_ChangedAtUtc] ON [sales].[OrderStatusHistory] ([OrderId], [ChangedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_OutboxMessages_Pending] ON [platform].[OutboxMessages] ([NextAttemptAtUtc], [OccurredAtUtc]) WHERE [ProcessedAtUtc] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Payments_OrderId_AttemptNumber] ON [payments].[Payments] ([OrderId], [AttemptNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Payments_ProviderOrderId] ON [payments].[Payments] ([ProviderOrderId]) WHERE [ProviderOrderId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Payments_ProviderPaymentId] ON [payments].[Payments] ([ProviderPaymentId]) WHERE [ProviderPaymentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Payments_Status_CreatedAtUtc] ON [payments].[Payments] ([Status], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_PaymentId_ReceivedAtUtc] ON [payments].[PaymentTransactions] ([PaymentId], [ReceivedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PaymentTransactions_ProviderEventId] ON [payments].[PaymentTransactions] ([ProviderEventId]) WHERE [ProviderEventId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_PriceHistory_VariantId_ChangedAtUtc] ON [catalog].[PriceHistory] ([VariantId], [ChangedAtUtc] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_ProductAttributes_AttributeDefinitionId] ON [catalog].[ProductAttributes] ([AttributeDefinitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductAttributes_ProductId_AttributeDefinitionId] ON [catalog].[ProductAttributes] ([ProductId], [AttributeDefinitionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_ProductImages_ProductId_DisplayOrder] ON [catalog].[ProductImages] ([ProductId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_ProductImages_VariantId] ON [catalog].[ProductImages] ([VariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Products_CategoryId_Status_PublishedAtUtc] ON [catalog].[Products] ([CategoryId], [Status], [PublishedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Products_Slug] ON [catalog].[Products] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Products_Status_IsBestseller] ON [catalog].[Products] ([Status], [IsBestseller]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Products_Status_IsFeatured] ON [catalog].[Products] ([Status], [IsFeatured]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Products_Status_IsNewArrival_PublishedAtUtc] ON [catalog].[Products] ([Status], [IsNewArrival], [PublishedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Products_SubcategoryId_Status] ON [catalog].[Products] ([SubcategoryId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Products_TaxClassId] ON [catalog].[Products] ([TaxClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_ProductVariants_ProductId_DisplayOrder] ON [catalog].[ProductVariants] ([ProductId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductVariants_Sku] ON [catalog].[ProductVariants] ([Sku]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ProductVariants_OneDefaultPerProduct] ON [catalog].[ProductVariants] ([ProductId]) WHERE [IsDefault] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_ExpiresAtUtc] ON [auth].[RefreshTokens] ([ExpiresAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_FamilyId] ON [auth].[RefreshTokens] ([FamilyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [auth].[RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId_RevokedAtUtc] ON [auth].[RefreshTokens] ([UserId], [RevokedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Refunds_IdempotencyKey] ON [payments].[Refunds] ([IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Refunds_OrderId] ON [payments].[Refunds] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Refunds_PaymentId] ON [payments].[Refunds] ([PaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Refunds_ProviderRefundId] ON [payments].[Refunds] ([ProviderRefundId]) WHERE [ProviderRefundId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Roles_NormalizedName] ON [auth].[Roles] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TaxClasses_Code] ON [catalog].[TaxClasses] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_UserRoles_RoleId] ON [auth].[UserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_MobileNumber] ON [auth].[Users] ([MobileNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_NormalizedEmail] ON [auth].[Users] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UserSecurityTokens_TokenHash] ON [auth].[UserSecurityTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_UserSecurityTokens_UserId_Purpose_ConsumedAtUtc] ON [auth].[UserSecurityTokens] ([UserId], [Purpose], [ConsumedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_WishlistItems_ProductId] ON [sales].[WishlistItems] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_WishlistItems_VariantId] ON [sales].[WishlistItems] ([VariantId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_WishlistItems_WishlistId_ProductId] ON [sales].[WishlistItems] ([WishlistId], [ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Wishlists_UserId] ON [sales].[Wishlists] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171059_InitialSchema'
)
BEGIN
    INSERT INTO [platform].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217171059_InitialSchema', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218025550_Phase8SecurityHardening'
)
BEGIN
    ALTER TABLE [auth].[Users] ADD [LockoutStreak] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218025550_Phase8SecurityHardening'
)
BEGIN
    CREATE TABLE [platform].[RateLimitCounters] (
        [PartitionKey] varchar(256) NOT NULL,
        [WindowStartUtc] datetimeoffset NOT NULL,
        [PermitCount] int NOT NULL,
        [WindowSeconds] int NOT NULL,
        CONSTRAINT [PK_RateLimitCounters] PRIMARY KEY ([PartitionKey]),
        CONSTRAINT [CK_RateLimitCounters_PermitCount] CHECK ([PermitCount] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218025550_Phase8SecurityHardening'
)
BEGIN
    EXEC(N'ALTER TABLE [auth].[Users] ADD CONSTRAINT [CK_Users_LockoutStreak] CHECK ([LockoutStreak] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218025550_Phase8SecurityHardening'
)
BEGIN
    INSERT INTO [platform].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218025550_Phase8SecurityHardening', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218031910_ContactMessages'
)
BEGIN
    CREATE TABLE [platform].[ContactMessages] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Email] varchar(254) NOT NULL,
        [Message] nvarchar(4000) NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [IpAddress] varchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        CONSTRAINT [PK_ContactMessages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218031910_ContactMessages'
)
BEGIN
    CREATE INDEX [IX_ContactMessages_CreatedAtUtc] ON [platform].[ContactMessages] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218031910_ContactMessages'
)
BEGIN
    CREATE INDEX [IX_ContactMessages_Email] ON [platform].[ContactMessages] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218031910_ContactMessages'
)
BEGIN
    INSERT INTO [platform].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218031910_ContactMessages', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229064226_CategoryImagesAndBlobMedia'
)
BEGIN
    CREATE TABLE [catalog].[CategoryImages] (
        [Id] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [Url] nvarchar(1024) NOT NULL,
        [AltText] nvarchar(256) NOT NULL,
        [Width] int NOT NULL,
        [Height] int NOT NULL,
        [DisplayOrder] int NOT NULL,
        [IsPrimary] bit NOT NULL,
        [IsBanner] bit NOT NULL,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_CategoryImages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CategoryImages_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [catalog].[Categories] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229064226_CategoryImagesAndBlobMedia'
)
BEGIN
    CREATE INDEX [IX_CategoryImages_CategoryId_DisplayOrder] ON [catalog].[CategoryImages] ([CategoryId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [platform].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229064226_CategoryImagesAndBlobMedia'
)
BEGIN
    INSERT INTO [platform].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229064226_CategoryImagesAndBlobMedia', N'10.0.16');
END;

COMMIT;
GO

