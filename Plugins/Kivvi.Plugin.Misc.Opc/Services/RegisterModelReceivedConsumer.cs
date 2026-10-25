using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Nop.Services.Events;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Models;
using Nop.Web.Models.Customer;

namespace Kivvi.Plugin.Misc.Opc.Services;

/// <summary>
/// Derives the confirmation values a simplified registration form does not ask for: when the form
/// posts no confirmation email, it mirrors the email; when it posts no confirmation password, it
/// mirrors the password. A form that does render the confirmation fields (the Voyage registration
/// page) is left to the core validation, so a mismatch is still reported.
///
/// Runs on <see cref="ModelReceivedEvent{T}"/>, published by <c>PublishModelEventsAttribute</c>
/// on <c>BaseController</c>, which fires after model binding but before the action reads
/// <c>ModelState.IsValid</c>.
///
/// The event is always published as <c>ModelReceivedEvent&lt;BaseNopModel&gt;</c>, never as the
/// concrete model type, so consuming <c>ModelReceivedEvent&lt;RegisterModel&gt;</c> silently never
/// fires - the model is type-checked here instead.
/// </summary>
public class RegisterModelReceivedConsumer : IConsumer<ModelReceivedEvent<BaseNopModel>>
{
    #region Fields

    private readonly IHttpContextAccessor _httpContextAccessor;

    #endregion

    #region Ctor

    public RegisterModelReceivedConsumer(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Clears the validation errors raised for a field that is not present on the form
    /// </summary>
    private static void ClearErrors(ModelStateDictionary modelState, string key)
    {
        if (modelState.TryGetValue(key, out var entry))
        {
            entry.Errors.Clear();
            entry.ValidationState = ModelValidationState.Valid;
        }
    }

    #endregion

    #region Methods

    public Task HandleEventAsync(ModelReceivedEvent<BaseNopModel> eventMessage)
    {
        if (eventMessage.Model is not RegisterModel model)
            return Task.CompletedTask;

        var request = _httpContextAccessor.HttpContext?.Request;
        var modelState = eventMessage.ModelState;

        if (!request.FormHasField(nameof(model.ConfirmEmail)))
        {
            model.ConfirmEmail = model.Email;
            ClearErrors(modelState, nameof(model.ConfirmEmail));
        }

        //absent (simplified form) or left empty (Voyage form, where the confirm row is hidden by
        //voyage.storefront.css). A filled-in confirmation that differs still fails core validation.
        if (!request.FormHasField(nameof(model.ConfirmPassword)) || string.IsNullOrEmpty(model.ConfirmPassword))
        {
            model.ConfirmPassword = model.Password;
            ClearErrors(modelState, nameof(model.ConfirmPassword));
        }

        return Task.CompletedTask;
    }

    #endregion
}
