namespace Nop.Plugin.Shipping.FixedByWeightByTotal.Services;

/// <summary>
/// Represents service for managing shipping method state/province restrictions
/// </summary>
public interface IShippingMethodStateService
{
    /// <summary>
    /// Get allowed state/province IDs for a shipping method
    /// </summary>
    /// <param name="shippingMethodId">Shipping method identifier</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the list of allowed state/province identifiers
    /// </returns>
    Task<IList<int>> GetAllowedStateProvinceIdsAsync(int shippingMethodId);

    /// <summary>
    /// Get allowed states for multiple shipping methods
    /// </summary>
    /// <param name="shippingMethodIds">Shipping method identifiers</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains a dictionary mapping shipping method IDs to their allowed state IDs
    /// </returns>
    Task<Dictionary<int, IList<int>>> GetAllowedStatesForShippingMethodsAsync(IEnumerable<int> shippingMethodIds);

    /// <summary>
    /// Save allowed states for a shipping method
    /// </summary>
    /// <param name="shippingMethodId">Shipping method identifier</param>
    /// <param name="stateProvinceIds">State/province identifiers</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    Task SaveAllowedStatesAsync(int shippingMethodId, IEnumerable<int> stateProvinceIds);

    /// <summary>
    /// Invalidate cache for shipping method state mappings
    /// </summary>
    /// <param name="shippingMethodId">Optional shipping method identifier to invalidate specific cache</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    Task InvalidateCacheAsync(int? shippingMethodId = null);

    /// <summary>
    /// Check if a shipping method is allowed for a specific state/province
    /// </summary>
    /// <param name="shippingMethodId">Shipping method identifier</param>
    /// <param name="stateProvinceId">State/province identifier (can be null for addresses without state)</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains true if the shipping method is allowed for the state, otherwise false
    /// </returns>
    Task<bool> IsShippingMethodAllowedForStateAsync(int shippingMethodId, int? stateProvinceId);
}
