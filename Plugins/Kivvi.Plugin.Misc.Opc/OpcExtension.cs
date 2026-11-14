using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Infrastructure;
using Nop.Services.Attributes;
using Nop.Services.Common;

namespace Kivvi.Plugin.Misc.Opc;

public static class OpcExtension
{
    private static SelectList ToSelectList(this IEnumerable<string> items)
    {
        if (items == null)
            return new SelectList(new string[] { });

        return new SelectList(items);
    }

    public static async Task<IList<SelectListItem>> GetAddressPropertiesAsync(bool excludeOrdineryFields = false)
    {
        var namesToRemove = new List<string> { nameof(Address.CustomAttributes), nameof(Address.CreatedOnUtc) };

        if (excludeOrdineryFields)
            namesToRemove.AddRange(new string[] { nameof(Address.FirstName), nameof(Address.LastName), nameof(Address.Email),
                nameof(Address.Company), nameof(Address.PhoneNumber), nameof(Address.FaxNumber) });

        var fields = typeof(Address).GetProperties().Select(x => x.Name).Except(namesToRemove).ToSelectList().ToList();

        var addressAttributeService = EngineContext.Current.Resolve<IAttributeService<AddressAttribute, AddressAttributeValue>>();
        var addressAttributes = await addressAttributeService.GetAllAttributesAsync();

        foreach (var attribute in addressAttributes)
        {
            fields.Add(new SelectListItem()
            {
                Text = attribute.Name,
                Value = string.Format(NopCommonDefaults.AddressAttributeControlName, attribute.Id)
            });
        }

        return fields;
    }

    public static IList<string> GetValues(this IEnumerable<SelectListItem> items)
    {
        if (items == null)
            return new List<string>();

        return items.Select(x => x.Value).ToList();
    }

    /// <summary>
    /// Whether the posted form carries an input with the given name. Used by the model-received
    /// consumers to fill in only the fields a simplified form leaves out: a theme whose form
    /// renders the field gets the core validation untouched. Without a form request this
    /// returns false, i.e. the field counts as left out.
    /// </summary>
    public static bool FormHasField(this HttpRequest request, string key)
    {
        return request != null && request.HasFormContentType && request.Form.ContainsKey(key);
    }

    /// <summary>
    /// The email a checkout address gets when the checkout form does not ask for one: the
    /// customer's account email, or for a guest a placeholder built from the phone number
    /// (customer GUID when there is no phone) on <see cref="OpcDefaults.GuestAddressEmailDomain"/>.
    /// Core AddressValidator always requires an address email, but the checkout field is optional.
    /// </summary>
    public static string GetCheckoutAddressEmail(Customer customer, string phoneNumber)
    {
        if (!string.IsNullOrWhiteSpace(customer?.Email))
            return customer.Email;

        var localPart = new string((phoneNumber ?? string.Empty).Where(char.IsDigit).ToArray());
        if (string.IsNullOrEmpty(localPart))
            localPart = (customer?.CustomerGuid ?? Guid.NewGuid()).ToString("N");

        return $"{localPart}@{OpcDefaults.GuestAddressEmailDomain}";
    }

    /// <summary>
    /// Whether a checkout address email still needs <see cref="GetCheckoutAddressEmail"/>: it is
    /// empty, or it is a placeholder made earlier. The OPC saves the address on field changes, so
    /// a placeholder can be made before the phone is typed - rebuilding it on every save lets it
    /// pick the phone up later. Any ".invalid" address counts, so placeholders made under an
    /// earlier domain are rebuilt too - such an address can never receive mail anyway.
    /// </summary>
    public static bool NeedsCheckoutAddressEmail(string email)
    {
        return string.IsNullOrWhiteSpace(email)
            || email.EndsWith(".invalid", StringComparison.InvariantCultureIgnoreCase);
    }

    public static bool TryGetValue<T>(this ISession session, string key, out T value)
    {
        value = default;

        var valueString = session.GetString(key);
        if (valueString == null)
            return false;

        value = JsonConvert.DeserializeObject<T>(valueString);
        return true;
    }
}