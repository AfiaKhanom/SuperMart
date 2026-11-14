using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using Nop.Plugin.Shipping.FixedByWeightByTotal.Domain;

namespace Nop.Plugin.Shipping.FixedByWeightByTotal.Migrations;

[NopMigration("2025/12/02 10:20:00:0000000", "Shipping.FixedByWeightByTotal Add ShippingMethod State mapping", MigrationProcessType.Update)]
public class AddShippingMethodStateMigration : AutoReversingMigration
{
    public override void Up()
    {
        Create.TableFor<ShippingMethodStateRecord>();

        // Create unique index on (ShippingMethodId, StateProvinceId)
        Create.Index("IX_ShippingMethodStateRecord_ShippingMethodId_StateProvinceId")
            .OnTable(nameof(ShippingMethodStateRecord))
            .OnColumn(nameof(ShippingMethodStateRecord.ShippingMethodId))
            .Ascending()
            .OnColumn(nameof(ShippingMethodStateRecord.StateProvinceId))
            .Ascending()
            .WithOptions()
            .Unique();
    }
}
