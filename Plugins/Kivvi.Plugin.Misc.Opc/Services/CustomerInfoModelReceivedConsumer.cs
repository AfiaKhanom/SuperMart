using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Nop.Core;
using Nop.Services.Events;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Models;
using Nop.Web.Models.Customer;

namespace Kivvi.Plugin.Misc.Opc.Services;

/// <summary>
/// Keeps the account email fixed on the "My account - Customer info" page. The card renders the
/// email as a read-only input, so the value posted back must be the customer's current address;
/// this consumer restores it, which makes the read-only attribute an interface hint rather than
/// the only thing standing between a hand-crafted POST and an email change.
///
/// Runs on <see cref="ModelReceivedEvent{T}"/>, published by <c>PublishModelEventsAttribute</c> on
/// <c>BaseController</c> after model binding but before the action reads <c>ModelState.IsValid</c>.
/// The event is always published as <c>ModelReceivedEvent&lt;BaseNopModel&gt;</c>, never as the
/// concrete model type, so the model is type-checked here instead.
/// </summary>
public class CustomerInfoModelReceivedConsumer : IConsumer<ModelReceivedEvent<BaseNopModel>>
{
    #region Fields

    private readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public CustomerInfoModelReceivedConsumer(IWorkContext workContext)
    {
        _workContext = workContext;
    }

    #endregion

    #region Methods

    public async Task HandleEventAsync(ModelReceivedEvent<BaseNopModel> eventMessage)
    {
        if (eventMessage.Model is not CustomerInfoModel model)
            return;

        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer is null)
            return;

        model.Email = customer.Email;

        if (eventMessage.ModelState.TryGetValue(nameof(model.Email), out var entry))
        {
            entry.Errors.Clear();
            entry.ValidationState = ModelValidationState.Valid;
        }
    }

    #endregion
}
