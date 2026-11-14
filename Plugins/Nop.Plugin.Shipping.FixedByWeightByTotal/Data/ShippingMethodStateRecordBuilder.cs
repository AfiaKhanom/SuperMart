using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Shipping.FixedByWeightByTotal.Domain;

namespace Nop.Plugin.Shipping.FixedByWeightByTotal.Data;

/// <summary>
/// Represents a shipping method state record entity builder
/// </summary>
public class ShippingMethodStateRecordBuilder : NopEntityBuilder<ShippingMethodStateRecord>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(ShippingMethodStateRecord.ShippingMethodId))
            .AsInt32()
            .NotNullable()
            .WithColumn(nameof(ShippingMethodStateRecord.StateProvinceId))
            .AsInt32()
            .NotNullable();
    }
}
