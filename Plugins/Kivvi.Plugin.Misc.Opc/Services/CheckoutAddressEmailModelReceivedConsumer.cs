using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Nop.Core;
using Nop.Services.Events;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Models;
using Nop.Web.Models.Checkout;
using Nop.Web.Models.Common;

namespace Kivvi.Plugin.Misc.Opc.Services;

/// <summary>
/// Gives a checkout address an email when none is posted. The OPC checkout does not ask for one
/// (the Voyage address partials hide the field), but core AddressValidator always requires it, so
/// the bound billing / shipping address would otherwise fail validation on a field the customer
/// cannot see. The value comes from <see cref="OpcExtension.GetCheckoutAddressEmail"/>.
///
/// Runs on <see cref="ModelReceivedEvent{T}"/>, published by <c>PublishModelEventsAttribute</c> on
/// <c>BaseController</c> after model binding but before the action reads <c>ModelState.IsValid</c>.
/// The event is always published as <c>ModelReceivedEvent&lt;BaseNopModel&gt;</c>, never as the
/// concrete model type, so the model is type-checked here instead.
/// </summary>
public class CheckoutAddressEmailModelReceivedConsumer : IConsumer<ModelReceivedEvent<BaseNopModel>>
{
    #region Fields

    private readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public CheckoutAddressEmailModelReceivedConsumer(IWorkContext workContext)
    {
        _workContext = workContext;
    }

    #endregion

    #region Utilities

    private async Task FillEmailAsync(AddressModel address, string prefix, ModelStateDictionary modelState)
    {
        if (address is null || !OpcExtension.NeedsCheckoutAddressEmail(address.Email))
            return;

        var customer = await _workContext.GetCurrentCustomerAsync();
        address.Email = OpcExtension.GetCheckoutAddressEmail(customer, address.PhoneNumber);

        if (modelState.TryGetValue($"{prefix}.{nameof(address.Email)}", out var entry))
        {
            entry.Errors.Clear();
            entry.ValidationState = ModelValidationState.Valid;
        }
    }

    #endregion

    #region Methods

    public async Task HandleEventAsync(ModelReceivedEvent<BaseNopModel> eventMessage)
    {
        switch (eventMessage.Model)
        {
            case CheckoutBillingAddressModel billing:
                await FillEmailAsync(billing.BillingNewAddress, nameof(billing.BillingNewAddress), eventMessage.ModelState);
                break;

            case CheckoutShippingAddressModel shipping:
                await FillEmailAsync(shipping.ShippingNewAddress, nameof(shipping.ShippingNewAddress), eventMessage.ModelState);
                break;
        }
    }

    #endregion
}
