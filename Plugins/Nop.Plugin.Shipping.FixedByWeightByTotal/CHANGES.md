# Changes

## Version 4.70.1 (2025-12-02)

### New Features

#### State/Province Restrictions for Shipping Methods

This update adds the ability to restrict shipping methods by state/province in addition to the existing country restrictions.

**Key Features:**
- Shipping methods can now be configured to only be available for specific states/provinces
- If no states are configured, the shipping method remains available for all states (within allowed countries)
- If a shipping address has no state/province, only methods without explicit state restrictions are shown
- Caching is implemented for state restriction lookups with automatic invalidation on save

**Database Changes:**
- New migration: `AddShippingMethodStateMigration` (2025/12/02 10:20:00)
- Creates table `ShippingMethodStateRecord` with columns:
  - `Id` (INT, PK, Identity)
  - `ShippingMethodId` (INT, NOT NULL) - references core ShippingMethod.Id
  - `StateProvinceId` (INT, NOT NULL) - references StateProvince.Id
- Unique index on (ShippingMethodId, StateProvinceId)

**Admin UI:**
- New "State Restrictions" button in the Fixed Rate shipping methods grid
- Dedicated page for managing state/province restrictions per shipping method
- Multi-select dropdown for selecting allowed states/provinces grouped by country

**How to Configure:**
1. Navigate to Configuration → Shipping → FixedByWeightByTotal plugin configuration
2. In the Fixed Rate section, click "State Restrictions" button for any shipping method
3. Select the states/provinces where this shipping method should be available
4. Leave empty to allow the method for all states (country restrictions still apply)
5. Click Save

**Behavior Rules:**
- Methods with state restrictions: Only available for addresses with matching StateProvinceId
- Methods without state restrictions: Available for all states (subject to country restrictions)
- Addresses without StateProvinceId: Only methods without explicit state restrictions are shown

**Technical Details:**
- Uses LINQ2DB for database queries (no EF Core)
- Uses FluentMigrator for schema changes with AutoReversingMigration
- All service methods are async
- Cache keys: `FixedByWeightByTotal.ShippingMethodStates.{shippingMethodId}`
- Cache is invalidated when state restrictions are saved

**New Files:**
- `Domain/ShippingMethodStateRecord.cs` - Entity class
- `Data/ShippingMethodStateRecordBuilder.cs` - LINQ2DB mapping
- `Migrations/AddShippingMethodStateMigration.cs` - FluentMigrator migration
- `Services/IShippingMethodStateService.cs` - Service interface
- `Services/ShippingMethodStateService.cs` - Service implementation
- `Models/ShippingMethodStateRestrictionsModel.cs` - Admin UI model
- `Views/StateRestrictions.cshtml` - Admin UI view

**Modified Files:**
- `FixedByWeightByTotalDefaults.cs` - Added cache key constants
- `Infrastructure/NopStartup.cs` - Registered new service
- `FixedByWeightByTotalComputationMethod.cs` - State filtering in shipping options, new localization resources
- `Controllers/FixedByWeightByTotalController.cs` - Added state restrictions actions
- `Views/_FixedRate.cshtml` - Added State Restrictions button column
