using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Nop.Core;
using Nop.Services.Events;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Models;
using Nop.Web.Models.Customer;

namespace Kivvi.Plugin.Misc.Opc.Services;

/// <summary>
/// Fills in the address fields the account address form no longer asks for. The Kivvi form
/// collects full name, street address, city and phone; the last name comes from the name split
/// done in the view, and the email is taken from the account so the address still carries a
/// contact address for order notifications.
///
/// Runs on <see cref="ModelReceivedEvent{T}"/>, published by <c>PublishModelEventsAttribute</c> on
/// <c>BaseController</c> after model binding but before the action reads <c>ModelState.IsValid</c>.
/// The event is always published as <c>ModelReceivedEvent&lt;BaseNopModel&gt;</c>, never as the
/// concrete model type, so the model is type-checked here instead.
/// </summary>
public class CustomerAddressModelReceivedConsumer : IConsumer<ModelReceivedEvent<BaseNopModel>>
{
    #region Fields

    private readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public CustomerAddressModelReceivedConsumer(IWorkContext workContext)
    {
        _workContext = workContext;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Clears the validation errors raised for a field that is not present on the form.
    /// The address sits under the "Address" prefix on <see cref="CustomerAddressEditModel"/>,
    /// so that is how its keys appear in <c>ModelState</c>.
    /// </summary>
    private static void ClearErrors(ModelStateDictionary modelState, string field)
    {
        if (modelState.TryGetValue($"Address.{field}", out var entry))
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

        //the visible field is a single "Full name" box; without scripting the hidden last name
        //arrives empty, so it falls back to the same dot the view's split uses
        if (string.IsNullOrWhiteSpace(address.LastName))
            address.LastName = ".";

        if (string.IsNullOrWhiteSpace(address.Email))
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            address.Email = customer?.Email;
        }

        var modelState = eventMessage.ModelState;

        ClearErrors(modelState, nameof(address.LastName));
        ClearErrors(modelState, nameof(address.Email));

        //fields the form does not render: their rules still run when the matching address
        //setting is enabled in admin, and the error would land on an input the customer
        //cannot see, leaving the page to silently redisplay itself. State/province and country
        //are not in this list - the form posts both (country from a hidden input), so their
        //errors belong on the visible select.
        ClearErrors(modelState, nameof(address.Company));
        ClearErrors(modelState, nameof(address.City));
        ClearErrors(modelState, nameof(address.County));
        ClearErrors(modelState, nameof(address.ZipPostalCode));
        ClearErrors(modelState, nameof(address.Address2));
        ClearErrors(modelState, nameof(address.FaxNumber));
    }

    #endregion
}
