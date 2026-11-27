using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;

namespace HealthNexus.Auth;

public sealed class HttpContextAntiforgeryStateProvider : AntiforgeryStateProvider, IDisposable
{
    private const string PersistedTokenKey = "HealthNexus.AntiforgeryRequestToken";

    private readonly PersistentComponentState? _componentState;
    private readonly PersistingComponentStateSubscription? _subscription;
    private readonly AntiforgeryRequestToken? _requestToken;

    public HttpContextAntiforgeryStateProvider(
        IServiceProvider services,
        IHttpContextAccessor httpContextAccessor,
        IAntiforgery antiforgery)
    {
        _componentState = services.GetService<PersistentComponentState>();

        if (_componentState?.TryTakeFromJson<AntiforgeryRequestToken>(PersistedTokenKey, out var persistedToken) == true)
        {
            _requestToken = persistedToken;
        }
        else if (httpContextAccessor.HttpContext is { } httpContext)
        {
            var tokens = antiforgery.GetAndStoreTokens(httpContext);
            if (tokens.RequestToken is { } requestToken)
            {
                _requestToken = new AntiforgeryRequestToken(requestToken, tokens.FormFieldName);
            }
        }

        if (_componentState is not null)
        {
            _subscription = _componentState.RegisterOnPersisting(PersistToken);
        }
    }

    public override AntiforgeryRequestToken? GetAntiforgeryToken() => _requestToken;

    public void Dispose() => _subscription?.Dispose();

    private Task PersistToken()
    {
        _componentState?.PersistAsJson(PersistedTokenKey, _requestToken);
        return Task.CompletedTask;
    }
}
