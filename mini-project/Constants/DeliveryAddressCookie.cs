namespace mini_project.Constants;

/// <summary>
/// Cookie that remembers which saved address the customer picked in the
/// navigation location picker. It only stores the ADDRESS id; ownership is
/// checked again against the signed-in user before it is used.
/// </summary>
public static class DeliveryAddressCookie
{
    public const string Name = "HonkaiDeliveryAddressId";

    public static int? Read(HttpRequest request)
    {
        if (request.Cookies.TryGetValue(Name, out var raw)
            && int.TryParse(raw, out var addressId)
            && addressId > 0)
        {
            return addressId;
        }

        return null;
    }

    public static CookieOptions CreateOptions()
    {
        return new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddDays(30),
        };
    }
}
