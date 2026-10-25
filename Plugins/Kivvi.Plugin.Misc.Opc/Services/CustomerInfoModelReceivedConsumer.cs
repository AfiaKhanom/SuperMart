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
/// Keeps the account email when the "My account - Customer info" form posts no email field, so a
/// form that does not render the email cannot blank it out. A form that does post the email (the
/// Voyage customer info page) is left to the core: the customer can change their email, subject
/// to the core uniqueness and re-validation rules.
///
/// Runs on <see cref="ModelReceivedEvent{T}"/>, published by <c>PublishModelEventsAttribute</c> on
/// <c>BaseController</c> after model binding but before the action reads <c>ModelState.IsValid</c>.
/// The event is always published as <c>ModelReceivedEvent&lt;BaseNopModel&gt;</c>, never as the
/// concrete model type, so the model is type-checked here instead.
/// </summary>
public class CustomerInfoModelReceivedConsumer : IConsumer<ModelReceivedEvent<BaseNopModel>>
{
    #region Fields

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public CustomerInfoModelReceivedConsumer(IHttpContextAccessor httpContextAccessor,
        IWorkContext workContext)
    {
        _httpContextAccessor = httpContextAccessor;
        _workContext = workContext;
    }

    #endregion

    #region Methods

    public async Task HandleEventAsync(ModelReceivedEvent<BaseNopModel> eventMessage)
    {
        if (eventMessage.Model is not CustomerInfoModel model)
            return;

        if (_httpContextAccessor.HttpContext?.Request.FormHasField(nameof(model.Email)) == true)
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
