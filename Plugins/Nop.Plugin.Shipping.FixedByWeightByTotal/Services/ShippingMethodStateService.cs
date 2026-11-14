using Nop.Core.Caching;
using Nop.Data;
using Nop.Plugin.Shipping.FixedByWeightByTotal.Domain;

namespace Nop.Plugin.Shipping.FixedByWeightByTotal.Services;

/// <summary>
/// Represents service for managing shipping method state/province restrictions
/// </summary>
public class ShippingMethodStateService : IShippingMethodStateService
{
    #region Fields

    protected readonly IRepository<ShippingMethodStateRecord> _shippingMethodStateRepository;
    protected readonly IStaticCacheManager _staticCacheManager;

    #endregion

    #region Ctor

    public ShippingMethodStateService(
        IRepository<ShippingMethodStateRecord> shippingMethodStateRepository,
        IStaticCacheManager staticCacheManager)
    {
        _shippingMethodStateRepository = shippingMethodStateRepository;
        _staticCacheManager = staticCacheManager;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Get allowed state/province IDs for a shipping method
    /// </summary>
    /// <param name="shippingMethodId">Shipping method identifier</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the list of allowed state/province identifiers
    /// </returns>
    public virtual async Task<IList<int>> GetAllowedStateProvinceIdsAsync(int shippingMethodId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(shippingMethodId);

        var cacheKey = _staticCacheManager.PrepareKeyForDefaultCache(
            FixedByWeightByTotalDefaults.ShippingMethodStatesCacheKey,
            shippingMethodId);

        return await _staticCacheManager.GetAsync(cacheKey, async () =>
        {
            var records = await _shippingMethodStateRepository.GetAllAsync(query =>
                query.Where(r => r.ShippingMethodId == shippingMethodId));

            return records.Select(r => r.StateProvinceId).ToList();
        });
    }

    /// <summary>
    /// Get allowed states for multiple shipping methods
    /// </summary>
    /// <param name="shippingMethodIds">Shipping method identifiers</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains a dictionary mapping shipping method IDs to their allowed state IDs
    /// </returns>
    public virtual async Task<Dictionary<int, IList<int>>> GetAllowedStatesForShippingMethodsAsync(IEnumerable<int> shippingMethodIds)
    {
        ArgumentNullException.ThrowIfNull(shippingMethodIds);

        var methodIdsList = shippingMethodIds.ToList();
        var result = new Dictionary<int, IList<int>>();

        // Initialize all method IDs with empty lists
        foreach (var methodId in methodIdsList)
        {
            result[methodId] = new List<int>();
        }

        if (!methodIdsList.Any())
            return result;

        // Single query to get all state mappings for all methods at once
        var allRecords = await _shippingMethodStateRepository.GetAllAsync(query =>
            query.Where(r => methodIdsList.Contains(r.ShippingMethodId)));

        // Group results by shipping method ID
        foreach (var record in allRecords)
        {
            if (result.TryGetValue(record.ShippingMethodId, out var stateList))
            {
                stateList.Add(record.StateProvinceId);
            }
        }

        return result;
    }

    /// <summary>
    /// Save allowed states for a shipping method
    /// </summary>
    /// <param name="shippingMethodId">Shipping method identifier</param>
    /// <param name="stateProvinceIds">State/province identifiers</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task SaveAllowedStatesAsync(int shippingMethodId, IEnumerable<int> stateProvinceIds)
    {
        ArgumentNullException.ThrowIfNull(stateProvinceIds);

        // Get existing records
        var existingRecords = await _shippingMethodStateRepository.GetAllAsync(query =>
            query.Where(r => r.ShippingMethodId == shippingMethodId));

        var existingStateIds = existingRecords.Select(r => r.StateProvinceId).ToHashSet();
        var newStateIds = stateProvinceIds.ToHashSet();

        // Delete records for states that are no longer allowed
        var recordsToDelete = existingRecords.Where(r => !newStateIds.Contains(r.StateProvinceId)).ToList();
        if (recordsToDelete.Any())
        {
            await _shippingMethodStateRepository.DeleteAsync(recordsToDelete, false);
        }

        // Add records for newly allowed states
        var statesToAdd = newStateIds.Except(existingStateIds).ToList();
        if (statesToAdd.Any())
        {
            var recordsToAdd = statesToAdd.Select(stateId => new ShippingMethodStateRecord
            {
                ShippingMethodId = shippingMethodId,
                StateProvinceId = stateId
            }).ToList();

            await _shippingMethodStateRepository.InsertAsync(recordsToAdd, false);
        }

        // Invalidate cache
        await InvalidateCacheAsync(shippingMethodId);
    }

    /// <summary>
    /// Invalidate cache for shipping method state mappings
    /// </summary>
    /// <param name="shippingMethodId">Optional shipping method identifier to invalidate specific cache</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task InvalidateCacheAsync(int? shippingMethodId = null)
    {
        await _staticCacheManager.RemoveByPrefixAsync(FixedByWeightByTotalDefaults.ShippingMethodStatesCachePrefix);
    }

    /// <summary>
    /// Check if a shipping method is allowed for a specific state/province
    /// </summary>
    /// <param name="shippingMethodId">Shipping method identifier</param>
    /// <param name="stateProvinceId">State/province identifier (can be null for addresses without state)</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains true if the shipping method is allowed for the state, otherwise false
    /// </returns>
    public virtual async Task<bool> IsShippingMethodAllowedForStateAsync(int shippingMethodId, int? stateProvinceId)
    {
        var allowedStates = await GetAllowedStateProvinceIdsAsync(shippingMethodId);

        // If no states are configured, the method is available for all states (within allowed countries)
        if (!allowedStates.Any())
            return true;

        // If shipping address has no state, only methods without explicit state restrictions should be shown
        if (!stateProvinceId.HasValue || stateProvinceId.Value == 0)
            return false;

        // Check if the state is in the allowed list
        return allowedStates.Contains(stateProvinceId.Value);
    }

    #endregion
}
