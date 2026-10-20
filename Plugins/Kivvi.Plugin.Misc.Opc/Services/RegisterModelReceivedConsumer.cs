using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Nop.Services.Events;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Models;
using Nop.Web.Models.Customer;

namespace Kivvi.Plugin.Misc.Opc.Services;

/// <summary>
/// Derives the values the simplified Kivvi registration form no longer asks for.
/// The card collects first name, email, street address, city, phone and password, so the
/// confirmation email mirrors the email and the confirmation password mirrors the password.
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

        var modelState = eventMessage.ModelState;

        //the email is entered once and the password once - mirror both into the
        //confirmation fields the form does not render
        model.ConfirmEmail = model.Email;
        model.ConfirmPassword = model.Password;

        ClearErrors(modelState, nameof(model.ConfirmEmail));
        ClearErrors(modelState, nameof(model.ConfirmPassword));

        return Task.CompletedTask;
    }

    #endregion
}
