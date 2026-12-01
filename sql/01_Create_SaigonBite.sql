/*
 SaigonBite - UC1 database schema
 Tier 2 target: SQL Server / ASP.NET MVC Database-First.
 Run this script once against the SQL Server Express instance .\SQLEXPRESS (or the same SQL Server instance configured in appsettings.json).
*/
IF DB_ID(N'SaigonBiteDb') IS NULL
    CREATE DATABASE SaigonBiteDb;
GO
USE SaigonBiteDb;
GO

CREATE TABLE dbo.Users
(
    UserId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Role            NVARCHAR(30) NOT NULL,
    DisplayName     NVARCHAR(100) NOT NULL,
    Email           NVARCHAR(255) NULL,
    PasswordHash    NVARCHAR(500) NOT NULL,
    IsActive        BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAt       DATETIMEOFFSET(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIMEOFFSET()),
    CONSTRAINT CK_Users_Role CHECK (Role IN
        (N'LocalCustomer', N'ForeignTourist', N'KitchenStaff', N'Shipper', N'SystemAdmin'))
);
CREATE UNIQUE INDEX UX_Users_Email ON dbo.Users(Email) WHERE Email IS NOT NULL;

CREATE TABLE dbo.LocalCustomerProfiles
(
    UserId      INT NOT NULL CONSTRAINT PK_LocalCustomerProfiles PRIMARY KEY,
    PhoneNumber VARCHAR(10) NOT NULL,
    CONSTRAINT FK_LocalCustomerProfiles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_LocalCustomerProfiles_Phone CHECK
      (LEN(PhoneNumber)=10 AND LEFT(PhoneNumber,2) IN ('03','05','07','08','09'))
);
CREATE UNIQUE INDEX UX_LocalCustomerProfiles_Phone ON dbo.LocalCustomerProfiles(PhoneNumber);

CREATE TABLE dbo.TouristProfiles
(
    UserId          INT NOT NULL CONSTRAINT PK_TouristProfiles PRIMARY KEY,
    PassportNumber  VARCHAR(9) NOT NULL,
    Nationality     NVARCHAR(80) NOT NULL,
    CONSTRAINT FK_TouristProfiles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_TouristProfiles_Passport CHECK
      (LEN(PassportNumber) BETWEEN 6 AND 9 AND PassportNumber NOT LIKE '%[^A-Za-z0-9]%')
);
CREATE UNIQUE INDEX UX_TouristProfiles_Passport ON dbo.TouristProfiles(PassportNumber);

CREATE TABLE dbo.Hubs
(
    HubId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Hubs PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    District    NVARCHAR(80) NOT NULL,
    Address     NVARCHAR(255) NOT NULL,
    Capacity    INT NOT NULL,
    IsActive    BIT NOT NULL CONSTRAINT DF_Hubs_IsActive DEFAULT (1),
    CONSTRAINT CK_Hubs_Capacity CHECK (Capacity > 0)
);

CREATE TABLE dbo.KitchenStaffProfiles
(
    UserId  INT NOT NULL CONSTRAINT PK_KitchenStaffProfiles PRIMARY KEY,
    HubId   INT NOT NULL,
    CONSTRAINT FK_KitchenStaffProfiles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_KitchenStaffProfiles_Hubs FOREIGN KEY (HubId) REFERENCES dbo.Hubs(HubId)
);

CREATE TABLE dbo.Brands
(
    BrandId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Brands PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    IsActive    BIT NOT NULL CONSTRAINT DF_Brands_IsActive DEFAULT (1)
);

CREATE TABLE dbo.HubBrands
(
    HubId   INT NOT NULL,
    BrandId INT NOT NULL,
    CONSTRAINT PK_HubBrands PRIMARY KEY (HubId, BrandId),
    CONSTRAINT FK_HubBrands_Hubs FOREIGN KEY (HubId) REFERENCES dbo.Hubs(HubId),
    CONSTRAINT FK_HubBrands_Brands FOREIGN KEY (BrandId) REFERENCES dbo.Brands(BrandId)
);

CREATE TABLE dbo.MenuItems
(
    MenuItemId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MenuItems PRIMARY KEY,
    BrandId     INT NOT NULL,
    Name        NVARCHAR(120) NOT NULL,
    Category    NVARCHAR(80) NOT NULL,
    Description NVARCHAR(500) NULL,
    Price       DECIMAL(12,2) NOT NULL,
    IsAvailable BIT NOT NULL CONSTRAINT DF_MenuItems_IsAvailable DEFAULT (1),
    IsActive    BIT NOT NULL CONSTRAINT DF_MenuItems_IsActive DEFAULT (1),
    CONSTRAINT FK_MenuItems_Brands FOREIGN KEY (BrandId) REFERENCES dbo.Brands(BrandId),
    CONSTRAINT CK_MenuItems_Price CHECK (Price >= 0)
);

CREATE TABLE dbo.Vouchers
(
    VoucherId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Vouchers PRIMARY KEY,
    Code            NVARCHAR(40) NOT NULL,
    Type            VARCHAR(10) NOT NULL,
    Value           DECIMAL(12,2) NOT NULL,
    MaxDiscount     DECIMAL(12,2) NOT NULL,
    MinSubtotal     DECIMAL(12,2) NOT NULL,
    ValidFrom       DATETIMEOFFSET(0) NOT NULL,
    ValidTo         DATETIMEOFFSET(0) NOT NULL,
    IsActive        BIT NOT NULL CONSTRAINT DF_Vouchers_IsActive DEFAULT (1),
    CONSTRAINT UQ_Vouchers_Code UNIQUE(Code),
    CONSTRAINT CK_Vouchers_Type CHECK (Type IN ('PERCENT','FIXED')),
    CONSTRAINT CK_Vouchers_Value CHECK (Value >= 0 AND MaxDiscount >= 0 AND MinSubtotal >= 0),
    CONSTRAINT CK_Vouchers_Dates CHECK (ValidTo >= ValidFrom)
);

CREATE TABLE dbo.Orders
(
    OrderId                 INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    OrderNumber             NVARCHAR(30) NOT NULL,
    CustomerId              INT NOT NULL,
    HubId                   INT NOT NULL,
    VoucherId               INT NULL,
    AssignedShipperId       INT NULL,
    PlacedAt                DATETIMEOFFSET(0) NOT NULL,
    Status                  NVARCHAR(30) NOT NULL,
    DeliveryAddress         NVARCHAR(500) NOT NULL,
    DeliveryNote            NVARCHAR(500) NULL,
    DistanceKm              DECIMAL(7,2) NOT NULL,
    LoadSnapshot            DECIMAL(7,4) NOT NULL,
    RainSnapshot            BIT NOT NULL,
    Subtotal                DECIMAL(12,2) NOT NULL,
    QuietKitchenDiscount    DECIMAL(12,2) NOT NULL,
    VoucherDiscount         DECIMAL(12,2) NOT NULL,
    FoodTotal               DECIMAL(12,2) NOT NULL,
    DeliveryFee             DECIMAL(12,2) NOT NULL,
    RushSurcharge           DECIMAL(12,2) NOT NULL,
    RainSurcharge           DECIMAL(12,2) NOT NULL,
    RoundedTotal            DECIMAL(12,2) NOT NULL,
    PaymentMethod           NVARCHAR(40) NOT NULL,
    CashConfirmed           BIT NOT NULL CONSTRAINT DF_Orders_CashConfirmed DEFAULT (0),
    -- Reproducible voucher terms for a Placed-order edit (BR17 snapshot behavior).
    VoucherCodeSnapshot     NVARCHAR(40) NULL,
    VoucherTypeSnapshot     VARCHAR(10) NULL,
    VoucherValueSnapshot    DECIMAL(12,2) NULL,
    VoucherMaxSnapshot      DECIMAL(12,2) NULL,
    VoucherMinSnapshot      DECIMAL(12,2) NULL,
    VoucherValidFromSnapshot DATETIMEOFFSET(0) NULL,
    VoucherValidToSnapshot  DATETIMEOFFSET(0) NULL,
    VoucherActiveSnapshot   BIT NULL,
    CONSTRAINT UQ_Orders_OrderNumber UNIQUE(OrderNumber),
    CONSTRAINT FK_Orders_Users_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Orders_Hubs FOREIGN KEY (HubId) REFERENCES dbo.Hubs(HubId),
    CONSTRAINT FK_Orders_Vouchers FOREIGN KEY (VoucherId) REFERENCES dbo.Vouchers(VoucherId),
    CONSTRAINT FK_Orders_Users_Shipper FOREIGN KEY (AssignedShipperId) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_Orders_Distance CHECK (DistanceKm >= 0),
    CONSTRAINT CK_Orders_Load CHECK (LoadSnapshot >= 0),
    CONSTRAINT CK_Orders_Status CHECK (Status IN
       (N'Placed',N'Confirmed',N'Preparing',N'Ready',N'Out for Delivery',N'Delivered',N'Cancelled',N'Failed'))
);
CREATE INDEX IX_Orders_Hub_Status ON dbo.Orders(HubId, Status);
CREATE INDEX IX_Orders_Customer_PlacedAt ON dbo.Orders(CustomerId, PlacedAt DESC);

CREATE TABLE dbo.OrderLines
(
    OrderLineId         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderLines PRIMARY KEY,
    OrderId             INT NOT NULL,
    MenuItemId          INT NOT NULL,
    ItemNameSnapshot    NVARCHAR(120) NOT NULL,
    CategorySnapshot    NVARCHAR(80) NOT NULL,
    UnitPriceSnapshot   DECIMAL(12,2) NOT NULL,
    Quantity            INT NOT NULL,
    LineTotal           DECIMAL(12,2) NOT NULL,
    CONSTRAINT FK_OrderLines_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(OrderId),
    CONSTRAINT FK_OrderLines_MenuItems FOREIGN KEY (MenuItemId) REFERENCES dbo.MenuItems(MenuItemId),
    CONSTRAINT CK_OrderLines_Quantity CHECK (Quantity BETWEEN 1 AND 20)
);
CREATE INDEX IX_OrderLines_OrderId ON dbo.OrderLines(OrderId);

CREATE TABLE dbo.Payments
(
    PaymentId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payments PRIMARY KEY,
    OrderId         INT NOT NULL,
    Method          NVARCHAR(40) NOT NULL,
    Amount          DECIMAL(12,2) NOT NULL,
    Status          NVARCHAR(30) NOT NULL,
    MockReference   NVARCHAR(80) NULL,
    PaidAt          DATETIMEOFFSET(0) NULL,
    RefundedAmount  DECIMAL(12,2) NOT NULL CONSTRAINT DF_Payments_Refunded DEFAULT (0),
    CONSTRAINT FK_Payments_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(OrderId),
    CONSTRAINT CK_Payments_Amount CHECK (Amount >= 0 AND RefundedAmount >= 0)
);
-- One payment record per order in this Tier 2 mock-payment implementation.
CREATE UNIQUE INDEX UX_Payments_OrderId ON dbo.Payments(OrderId);

CREATE TABLE dbo.OrderStatusHistories
(
    StatusHistoryId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderStatusHistories PRIMARY KEY,
    OrderId          INT NOT NULL,
    FromStatus       NVARCHAR(30) NULL,
    ToStatus         NVARCHAR(30) NOT NULL,
    ChangedByUserId  INT NOT NULL,
    ChangedAt        DATETIMEOFFSET(0) NOT NULL,
    Reason           NVARCHAR(500) NULL,
    CashConfirmed    BIT NOT NULL CONSTRAINT DF_OrderStatusHistories_CashConfirmed DEFAULT (0),
    CONSTRAINT FK_OrderStatusHistories_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(OrderId),
    CONSTRAINT FK_OrderStatusHistories_Users FOREIGN KEY (ChangedByUserId) REFERENCES dbo.Users(UserId)
);
CREATE INDEX IX_OrderStatusHistories_OrderId_ChangedAt ON dbo.OrderStatusHistories(OrderId, ChangedAt);

CREATE TABLE dbo.SystemSettings
(
    SettingKey  NVARCHAR(100) NOT NULL CONSTRAINT PK_SystemSettings PRIMARY KEY,
    SettingValue NVARCHAR(200) NOT NULL,
    UpdatedAt   DATETIMEOFFSET(0) NOT NULL CONSTRAINT DF_SystemSettings_UpdatedAt DEFAULT (SYSDATETIMEOFFSET())
);
GO
