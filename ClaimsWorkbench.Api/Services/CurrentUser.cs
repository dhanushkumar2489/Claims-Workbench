namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// The user who is acting. There is no authentication in this version (see README "Known gaps"),
/// so the name comes from configuration (Workbench:CurrentUser). With real auth, only this class
/// would change, for example to read the name claim from HttpContext.User.
/// </summary>
public class CurrentUser(IConfiguration config)
{
    public string Name { get; } = config["Workbench:CurrentUser"] is { Length: > 0 } name ? name : "Demo Adjuster";
}
