using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Nop.Core;
using Nop.Services.Events;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Models;
using Nop.Web.Models.Customer;

namespace Kivvi.Plugin.Misc.Opc.Services;

/// <summary>
/// Fills in the address fields a simplified account address form does not ask for. Each fallback
/// and each validation clear applies only when the posted form has no input for that field: the
/// Kivvi form (full name, street address, city, phone) gets its last name and email filled in,
/// while a form that renders the field (the core address form Voyage uses) keeps the core
/// validation, so a required field left empty still blocks the save.
///
/// Runs on <see cref="ModelReceivedEvent{T}"/>, published by <c>PublishModelEventsAttribute</c> on
/// <c>BaseController</c> after model binding but before the action reads <c>ModelState.IsValid</c>.
/// The event is always published as <c>ModelReceivedEvent&lt;BaseNopModel&gt;</c>, never as the
/// concrete model type, so the model is type-checked here instead.
/// </summary>
public class CustomerAddressModelReceivedConsumer : IConsumer<ModelReceivedEvent<BaseNopModel>>
{
    #region Fields

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public CustomerAddressModelReceivedConsumer(IHttpContextAccessor httpContextAccessor,
        IWorkContext workContext)
    {
        _httpContextAccessor = httpContextAccessor;
        _workContext = workContext;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// The address sits under the "Address" prefix on <see cref="CustomerAddressEditModel"/>, so
    /// that is how its keys appear in both the posted form and <c>ModelState</c>
    /// </summary>
    private static string Key(string field) => $"Address.{field}";

    /// <summary>
    /// Clears the validation errors raised for a field that is not present on the form
    /// </summary>
    private static void ClearErrors(ModelStateDictionary modelState, string field)
    {
        if (modelState.TryGetValue(Key(field), out var entry))
        {
            entry.Errors.Clear();
            entry.ValidationState = ModelValidationState.Valid;
        }
    }

    #endregion

    #region Methods

    public async Task HandleEventAsync(ModelReceivedEvent<BaseNopModel> eventMessage)
    {
        if (eventMessage.Model is not CustomerAddressEditModel model)
            return;

        var address = model.Address;
        if (address is null)
            return;

        var request = _httpContextAccessor.HttpContext?.Request;
        var modelState = eventMessage.ModelState;

        //the Kivvi form has a single "Full name" box and no last name input; it falls back to the
        //same dot the view's name split uses
        if (!request.FormHasField(Key(nameof(address.LastName))))
        {
            if (string.IsNullOrWhiteSpace(address.LastName))
                address.LastName = ".";

            ClearErrors(modelState, nameof(address.LastName));
        }

        //no email input: the address still needs a contact address for order notifications
        if (!request.FormHasField(Key(nameof(address.Email))))
        {
            if (string.IsNullOrWhiteSpace(address.Email))
            {
                var customer = await _workContext.GetCurrentCustomerAsync();
                address.Email = customer?.Email;
            }

            ClearErrors(modelState, nameof(address.Email));
        }

        //fields a simplified form does not render: their rules still run when the matching address
        //setting is enabled in admin, and the error would land on an input the customer cannot
        //see. State/province and country are not in this list - forms post both, so their errors
        //belong on the visible select.
        foreach (var field in new[]
        {
            nameof(address.Company),
            nameof(address.City),
            nameof(address.County),
            nameof(address.ZipPostalCode),
            nameof(address.Address2),
            nameof(address.FaxNumber)
        })
        {
            if (!request.FormHasField(Key(field)))
                ClearErrors(modelState, field);
        }
    }

    #endregion
}
