using System.Collections.Generic;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Security;
using Nop.Services.Security;

namespace Kivvi.Plugin.Misc.ImageOptimizer;

public class ImageOptimizerPermissionProvider : IPermissionProvider
{
    public static readonly PermissionRecord ManageImageOptimizer = new()
    {
        Name = "Kivvi Image Optimizer. Manage image optimizer",
        SystemName = "ManageKivviImageOptimizer",
        Category = "Kivvi"
    };

    public HashSet<(string systemRoleName, PermissionRecord[] permissions)> GetDefaultPermissions()
    {
        return new HashSet<(string, PermissionRecord[])>
        {
            (
                NopCustomerDefaults.AdministratorsRoleName,
                new[] { ManageImageOptimizer }
            )
        };
    }

    public IEnumerable<PermissionRecord> GetPermissions()
    {
        return new[] { ManageImageOptimizer };
    }
}
