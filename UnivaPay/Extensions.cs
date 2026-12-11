// <copyright file="Extensions.cs" company="Univapay">
// Hand-authored SDK extensions kept OUTSIDE the generated files.
//
// APIMatic regenerates the Api classes on every build, so any customization
// injected into those files risks a merge conflict whenever the spec changes
// nearby. The generated Api classes are not declared `partial`, so these
// helpers are C# extension methods living in a file APIMatic never generates —
// regeneration can never conflict with them.
//
// The helpers mirror the equivalent methods in the other UnivaPay SDKs
// (pollCharge / poll_charge in TypeScript, Python, Java, PHP and Ruby):
// re-issue the resource GET with polling=true until the resource leaves its
// initial state, up to a bounded number of attempts.
//
// Note there is deliberately no delay between attempts. Each request carries
// polling=true, which makes the server hold it open for up to 3 seconds, so
// the loop is already self-throttling (roughly one request per 3s against an
// exact-URL burst of 10 that refills at 2/s). Adding a delay would diverge
// from the other SDKs; dropping polling=true would turn this into the
// high-frequency polling loop the API documentation warns against.
// </copyright>
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnivaPay.Apis;
using UnivaPay.Http.Response;

namespace UnivaPay.Apis
{
    /// <summary>
    /// Polling helpers that re-issue a resource request with
    /// <c>polling=true</c> until the resource leaves its initial state.
    /// </summary>
    public static class PollingExtensions
    {
        /// <summary>
        /// Number of polling attempts used when the caller does not specify one.
        /// Matches the default in the other UnivaPay SDKs.
        /// </summary>
        public const int DefaultPollAttempts = 10;

        /// <summary>
        /// Polls a charge with <c>polling=true</c> until it transitions out of
        /// its current status, or until <paramref name="maxAttempts"/> is
        /// exhausted.
        /// </summary>
        /// <remarks>
        /// Transition-aware: polling a <c>pending</c> charge stops on any other
        /// status, polling an <c>awaiting</c> charge (e.g. after a 3DS redirect)
        /// waits for <c>authorized</c>/<c>successful</c>/<c>failed</c>/
        /// <c>error</c>/<c>canceled</c>, and polling an <c>authorized</c> charge
        /// waits for its capture outcome. A charge already in a final status is
        /// returned immediately.
        /// A charge that has not transitioned when the attempts run out is
        /// returned as-is: that is a poll timeout, not a failure, and the caller
        /// should fall back to the webhook rather than treating the payment as
        /// failed. Errors from the underlying request propagate immediately;
        /// retrying transient gateway errors (502, 503, 504) is left to the
        /// caller. A <paramref name="maxAttempts"/> of zero or less skips the
        /// loop and fetches once (without holding).
        /// </remarks>
        public static async Task<ApiResponse<Models.Charge>> PollChargeAsync(
                this ChargesApi api,
                Guid storeId,
                Guid id,
                int maxAttempts = PollingExtensions.DefaultPollAttempts,
                CancellationToken cancellationToken = default)
        {
            if (api == null)
            {
                throw new ArgumentNullException(nameof(api));
            }

            // Instant read (no hold) to key the transition map off the charge's
            // current status; a held first read could observe a transition and
            // re-key the map one state too far.
            var response = await api.GetChargeAsync(storeId, id, null, cancellationToken)
                .ConfigureAwait(false);
            var baseline = response.Data?.Status ?? Models.ChargeStatus.Pending;
            var targets = ChargeTargets(baseline);
            if (targets == null)
            {
                // Already in a final status polling cannot leave.
                return response;
            }

            // maxAttempts is honoured as given; zero or less means "fetch once".
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                response = await api.GetChargeAsync(storeId, id, true, cancellationToken)
                    .ConfigureAwait(false);
                if (response.Data?.Status != null
                    && Array.IndexOf(targets, response.Data.Status.Value) >= 0)
                {
                    return response;
                }
            }

            // Attempts exhausted: a poll timeout, not a failure.
            return response;
        }

        /// <summary>
        /// Polls a refund with <c>polling=true</c> until it reaches a final
        /// state, or until <paramref name="maxAttempts"/> is exhausted.
        /// See <see cref="PollChargeAsync"/> for timeout and error semantics.
        /// </summary>
        public static async Task<ApiResponse<Models.Refund>> PollRefundAsync(
                this RefundsApi api,
                Guid storeId,
                Guid chargeId,
                Guid id,
                int maxAttempts = PollingExtensions.DefaultPollAttempts,
                CancellationToken cancellationToken = default)
        {
            if (api == null)
            {
                throw new ArgumentNullException(nameof(api));
            }

            // maxAttempts is honoured as given; zero or less means "fetch once".
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                var response = await api.GetRefundAsync(storeId, chargeId, id, true, cancellationToken)
                    .ConfigureAwait(false);
                if (response.Data?.Status != null && IsTerminal(response.Data.Status.Value))
                {
                    return response;
                }
            }

            return await api.GetRefundAsync(storeId, chargeId, id, true, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Polls a cancel with <c>polling=true</c> until it reaches a final
        /// state, or until <paramref name="maxAttempts"/> is exhausted.
        /// See <see cref="PollChargeAsync"/> for timeout and error semantics.
        /// </summary>
        public static async Task<ApiResponse<Models.Cancel>> PollCancelAsync(
                this CancelsApi api,
                Guid storeId,
                Guid chargeId,
                Guid id,
                int maxAttempts = PollingExtensions.DefaultPollAttempts,
                CancellationToken cancellationToken = default)
        {
            if (api == null)
            {
                throw new ArgumentNullException(nameof(api));
            }

            // maxAttempts is honoured as given; zero or less means "fetch once".
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                var response = await api.GetCancelAsync(storeId, chargeId, id, true, cancellationToken)
                    .ConfigureAwait(false);
                if (response.Data?.Status != null && IsTerminal(response.Data.Status.Value))
                {
                    return response;
                }
            }

            return await api.GetCancelAsync(storeId, chargeId, id, true, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Polls a subscription with <c>polling=true</c> until it leaves
        /// <c>unverified</c>, or until <paramref name="maxAttempts"/> is
        /// exhausted. See <see cref="PollChargeAsync"/> for timeout and error
        /// semantics.
        /// </summary>
        /// <remarks>
        /// Expressed as "any status other than unverified" rather than a list of
        /// final states, matching the other UnivaPay SDKs: a subscription's poll
        /// ends on the first transition, and new statuses must not silently
        /// change that.
        /// </remarks>
        public static async Task<ApiResponse<Models.Subscription>> PollSubscriptionAsync(
                this SubscriptionsApi api,
                Guid storeId,
                Guid id,
                int maxAttempts = PollingExtensions.DefaultPollAttempts,
                CancellationToken cancellationToken = default)
        {
            if (api == null)
            {
                throw new ArgumentNullException(nameof(api));
            }

            // maxAttempts is honoured as given; zero or less means "fetch once".
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                var response = await api.GetSubscriptionAsync(storeId, id, true, cancellationToken)
                    .ConfigureAwait(false);
                if (response.Data?.Status != null
                    && response.Data.Status.Value != Models.SubscriptionStatus.Unverified)
                {
                    return response;
                }
            }

            return await api.GetSubscriptionAsync(storeId, id, true, cancellationToken)
                .ConfigureAwait(false);
        }


        /// <summary>
        /// Reports whether a charge has left <c>pending</c>. Wider than the four
        /// final states on purpose: the internal poll ends as soon as any
        /// transition out of <c>pending</c> occurs.
        /// </summary>
        /// <summary>
        /// Returns the statuses that end a poll started from the given status —
        /// the valid transitions out of each non-final charge status. Polling
        /// stops only when the charge reaches a status reachable from where it
        /// started. Null means the status is already final and there is nothing
        /// to poll for.
        /// </summary>
        private static Models.ChargeStatus[] ChargeTargets(Models.ChargeStatus status)
        {
            switch (status)
            {
                case Models.ChargeStatus.Pending:
                    return new[]
                    {
                        Models.ChargeStatus.Awaiting,
                        Models.ChargeStatus.Authorized,
                        Models.ChargeStatus.Successful,
                        Models.ChargeStatus.Failed,
                        Models.ChargeStatus.Error,
                        Models.ChargeStatus.Canceled,
                    };
                case Models.ChargeStatus.Awaiting:
                    return new[]
                    {
                        Models.ChargeStatus.Authorized,
                        Models.ChargeStatus.Successful,
                        Models.ChargeStatus.Failed,
                        Models.ChargeStatus.Error,
                        Models.ChargeStatus.Canceled,
                    };
                case Models.ChargeStatus.Authorized:
                    return new[]
                    {
                        Models.ChargeStatus.Successful,
                        Models.ChargeStatus.Failed,
                        Models.ChargeStatus.Error,
                        Models.ChargeStatus.Canceled,
                    };
                default:
                    return null;
            }
        }

        /// <summary>Reports whether a refund has reached a final state.</summary>
        private static bool IsTerminal(Models.RefundStatus status)
        {
            switch (status)
            {
                case Models.RefundStatus.Successful:
                case Models.RefundStatus.Failed:
                case Models.RefundStatus.Error:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Reports whether a cancel has reached a final state.</summary>
        private static bool IsTerminal(Models.CancelStatus status)
        {
            switch (status)
            {
                case Models.CancelStatus.Successful:
                case Models.CancelStatus.Failed:
                case Models.CancelStatus.Error:
                    return true;
                default:
                    return false;
            }
        }
    }
}

namespace UnivaPay
{
    using System.Text.RegularExpressions;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Reads the context a UnivaPay app token was issued for out of its JWT.
    /// </summary>
    /// <remarks>
    /// A store-level app token carries both a <c>merchant_id</c> and a
    /// <c>store_id</c> claim; a merchant-level token carries only
    /// <c>merchant_id</c>.
    /// <para>
    /// Decoding only reads the payload segment — it does <b>not</b> verify the
    /// signature, which is deliberate. The value is the caller's own credential,
    /// already trusted by virtue of being configured on the client; nothing here
    /// is an authorization decision. Never use these values to authenticate a
    /// third party's token.
    /// </para>
    /// <para>
    /// These are extension methods rather than members of the generated client
    /// because <see cref="UnivapayClientSdkClient"/> is sealed and regenerated on
    /// every build; living in a file APIMatic never generates means regeneration
    /// can never conflict with them.
    /// </para>
    /// </remarks>
    public static class AppJwtExtensions
    {
        /// <summary>
        /// Matches the canonical 8-4-4-4-12 hexadecimal UUID form.
        /// </summary>
        /// <remarks>
        /// <c>Guid.TryParse</c> is considerably more lenient — it also accepts
        /// braced and undashed forms — so a claim is pattern-checked before being
        /// parsed, keeping every SDK's behaviour identical.
        /// <para>
        /// Anchored with <c>\A</c> and <c>\z</c> rather than <c>^</c> and <c>$</c>:
        /// in .NET <c>$</c> also matches immediately before a trailing newline, and
        /// <c>^</c> would match at every line start if anyone ever added
        /// <c>RegexOptions.Multiline</c>. These two anchors mean the whole string
        /// must be the UUID, whatever options are set.
        /// </para>
        /// </remarks>
        private static readonly Regex UuidPattern = new Regex(
            @"\A[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\z",
            RegexOptions.Compiled);

        /// <summary>
        /// Gets the merchant this client's app token was issued for, decoded from
        /// the configured JWT.
        /// </summary>
        /// <remarks>
        /// Both merchant-level and store-level app tokens carry a merchant, so
        /// this is set for either kind of token.
        /// </remarks>
        /// <param name="client">The client whose JWT is read.</param>
        /// <returns>
        /// The merchant id, or null if no JWT is configured or its
        /// <c>merchant_id</c> claim is absent or not a UUID.
        /// </returns>
        public static Guid? GetCurrentMerchantId(this UnivapayClientSdkClient client)
        {
            return ReadUuidClaim(JwtTokenOrNull(client), "merchant_id");
        }

        /// <summary>
        /// Gets the store this client's app token was issued for, decoded from the
        /// configured JWT.
        /// </summary>
        /// <remarks>
        /// Only store-level app tokens are scoped to a store. A merchant-level
        /// token carries no <c>store_id</c> claim, so this returns null for one —
        /// use <c>client.StoresApi</c> to list the merchant's stores instead.
        /// </remarks>
        /// <param name="client">The client whose JWT is read.</param>
        /// <returns>
        /// The store id, or null if no JWT is configured or its <c>store_id</c>
        /// claim is absent or not a UUID.
        /// </returns>
        public static Guid? GetCurrentStoreId(this UnivapayClientSdkClient client)
        {
            return ReadUuidClaim(JwtTokenOrNull(client), "store_id");
        }

        /// <summary>The configured JWT, or null when no credentials are set.</summary>
        private static string JwtTokenOrNull(UnivapayClientSdkClient client)
        {
            return client?.BearerAuthCredentials?.JwtToken;
        }

        /// <summary>
        /// Decodes the payload segment of a JWT without verifying its signature.
        /// </summary>
        /// <returns>
        /// The payload claims, or null unless the token is a well-formed
        /// three-segment JWT whose payload segment is base64url-encoded JSON
        /// describing an object.
        /// </returns>
        private static JObject DecodePayload(string jwtToken)
        {
            if (string.IsNullOrEmpty(jwtToken))
            {
                return null;
            }

            var segments = jwtToken.Split('.');
            if (segments.Length != 3)
            {
                return null;
            }

            // Convert.FromBase64String needs standard base64 with padding, so
            // translate base64url and pad first.
            var base64 = segments[1].Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '=');

            string json;
            try
            {
                json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(base64));
            }
            catch (FormatException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }

            try
            {
                return JObject.Parse(json);
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Reads a claim from a JWT payload and returns it only if it is a UUID.
        /// </summary>
        /// <remarks>
        /// Anything else — claim absent, null, not a string, or a string that is
        /// not a canonical UUID — yields null, so a caller never has to
        /// distinguish "not set" from "could not decode".
        /// </remarks>
        private static Guid? ReadUuidClaim(string jwtToken, string claim)
        {
            var payload = DecodePayload(jwtToken);
            if (payload == null)
            {
                return null;
            }

            if (!(payload[claim] is JValue value) || value.Type != JTokenType.String)
            {
                return null;
            }

            var text = value.Value<string>();
            if (text == null || !UuidPattern.IsMatch(text))
            {
                return null;
            }

            return Guid.TryParse(text, out var parsed) ? parsed : (Guid?)null;
        }

        /// <summary>
        /// Retrieves a charge without being given a store id.
        /// </summary>
        /// <remarks>
        /// <c>/stores/{storeId}/charges/{id}</c> needs a store, which callers
        /// would otherwise have to persist alongside every charge id — but a
        /// store-level app token already carries one, so this reads it from the
        /// configured token and then behaves exactly like
        /// <c>client.ChargesApi.GetCharge</c>.
        /// </remarks>
        /// <param name="client">The client whose token supplies the store.</param>
        /// <param name="chargeId">The unique identifier of the charge.</param>
        /// <param name="polling">
        /// If true, instructs the API to internally poll the charge status until
        /// it leaves 'pending'.
        /// </param>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim — a
        /// merchant-level token, or none at all. Thrown before any request is
        /// built. Resolve the store yourself (see <c>client.StoresApi</c>) and
        /// call <c>client.ChargesApi.GetCharge</c> with it.
        /// </exception>
        public static ApiResponse<Models.Charge> GetCharge(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            bool? polling = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch ChargesApi even on
            // the failure path.
            var storeId = RequireStoreId(
                client,
                "GetCharge(chargeId)",
                "GetCharge(storeId, chargeId) on ChargesApi");
            return client.ChargesApi.GetCharge(storeId, chargeId, polling);
        }

        /// <summary>
        /// Retrieves a charge without being given a store id, asynchronously.
        /// </summary>
        /// <param name="client">The client whose token supplies the store.</param>
        /// <param name="chargeId">The unique identifier of the charge.</param>
        /// <param name="polling">
        /// If true, instructs the API to internally poll the charge status until
        /// it leaves 'pending'.
        /// </param>
        /// <param name="cancellationToken">cancellationToken.</param>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Charge>> GetChargeAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            bool? polling = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetCharge(chargeId)",
                "GetCharge(storeId, chargeId) on ChargesApi");
            return client.ChargesApi.GetChargeAsync(
                storeId, chargeId, polling, cancellationToken);
        }

        /// <summary>
        /// Asserts that a store id was resolvable from the configured app token.
        /// </summary>
        /// <remarks>
        /// The message deliberately says nothing about the token itself: the
        /// credential and its claims must never reach an exception message or a
        /// log. A merchant-level token arriving here is not a broken token — it
        /// is simply not scoped to a store.
        /// </remarks>
        private static Guid RequireStoreId(
            UnivapayClientSdkClient client,
            string shortcut,
            string explicit_)
        {
            var storeId = client.GetCurrentStoreId();
            if (storeId == null)
            {
                throw new InvalidOperationException(
                    shortcut + " requires a store-level App Token: the configured " +
                    "token carries no usable \"store_id\" claim. Use a store-level App Token, " +
                    "or call " + explicit_ + " with an explicit " +
                    "store id.");
            }

            return storeId.Value;
        }

        /// <summary>
        /// Asserts that a merchant id was resolvable from the configured app token.
        /// </summary>
        /// <remarks>
        /// The store guard's sibling, for the one shortcut whose endpoint is
        /// scoped by both ids (<c>ListSubscriptionCharges</c>). Every app token
        /// carries a <c>merchant_id</c>, so unlike the store guard this is not a
        /// case callers are expected to hit: it fires only for a token that could
        /// not be decoded at all, and exists so that failure surfaces locally
        /// instead of as a request to <c>/merchants/null/…</c>.
        /// </remarks>
        private static Guid RequireMerchantId(
            UnivapayClientSdkClient client,
            string shortcut,
            string explicit_)
        {
            var merchantId = client.GetCurrentMerchantId();
            if (merchantId == null)
            {
                // Same rule as the store guard: nothing about the token or its claims.
                throw new InvalidOperationException(
                    shortcut + " requires an App Token carrying a merchant: the configured " +
                    "token carries no usable \"merchant_id\" claim. Use a valid App Token, " +
                    "or call " + explicit_ + " with an explicit " +
                    "merchant id.");
            }

            return merchantId.Value;
        }

        // -- Store-scoped convenience calls -----------------------------------
        //
        // Each reads the store id from the configured app token and then
        // delegates to the controller method that takes one, forwarding every
        // remaining argument unchanged. They exist so a merchant never has to
        // persist a store id alongside every charge, refund, cancel or
        // subscription id.
        //
        // GetCharge(chargeId) above was the first of these; these follow its
        // shape exactly. Each operation has a sync and an async form, matching
        // its controller -- except the Poll* helpers, which exist only as
        // *Async, so the shortcuts do too.

        /// <summary>Signature named in the two-guard shortcut's errors.</summary>
        private const string SubscriptionChargesShortcut =
            "ListSubscriptionCharges(subscriptionId)";

        /// <summary>Explicit-ids call those errors point callers to.</summary>
        private const string SubscriptionChargesExplicit =
            "ListSubscriptionCharges(merchantId, storeId, subscriptionId) on SubscriptionsApi";

        /// <summary>As above, for the asynchronous form.</summary>
        private const string SubscriptionChargesAsyncShortcut =
            "ListSubscriptionChargesAsync(subscriptionId)";

        /// <summary>As above, for the asynchronous form.</summary>
        private const string SubscriptionChargesAsyncExplicit =
            "ListSubscriptionChargesAsync(merchantId, storeId, subscriptionId) on SubscriptionsApi";

        /// <summary>
        /// Lists a charge's refunds without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.RefundsApi.ListRefunds</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.RefundList> ListRefunds(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            string metadata = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "ListRefunds(chargeId)",
                "ListRefunds(storeId, chargeId) on RefundsApi");
            return client.RefundsApi.ListRefunds(storeId, chargeId, limit, cursor, cursorDirection, metadata);
        }

        /// <summary>
        /// Lists a charge's refunds without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.RefundList>> ListRefundsAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            string metadata = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListRefundsAsync(chargeId)",
                "ListRefundsAsync(storeId, chargeId) on RefundsApi");
            return client.RefundsApi.ListRefundsAsync(storeId, chargeId, limit, cursor, cursorDirection, metadata, cancellationToken);
        }

        /// <summary>
        /// Refunds a charge without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.RefundsApi.CreateRefund</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Refund> CreateRefund(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Models.RefundCreateRequest body,
            string idempotencyKey = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "CreateRefund(chargeId, body)",
                "CreateRefund(storeId, chargeId, body) on RefundsApi");
            return client.RefundsApi.CreateRefund(storeId, chargeId, body, idempotencyKey);
        }

        /// <summary>
        /// Refunds a charge without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Refund>> CreateRefundAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Models.RefundCreateRequest body,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "CreateRefundAsync(chargeId, body)",
                "CreateRefundAsync(storeId, chargeId, body) on RefundsApi");
            return client.RefundsApi.CreateRefundAsync(storeId, chargeId, body, idempotencyKey, cancellationToken);
        }

        /// <summary>
        /// Retrieves a refund without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.RefundsApi.GetRefund</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Refund> GetRefund(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            bool? polling = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "GetRefund(chargeId, id)",
                "GetRefund(storeId, chargeId, id) on RefundsApi");
            return client.RefundsApi.GetRefund(storeId, chargeId, id, polling);
        }

        /// <summary>
        /// Retrieves a refund without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Refund>> GetRefundAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            bool? polling = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetRefundAsync(chargeId, id)",
                "GetRefundAsync(storeId, chargeId, id) on RefundsApi");
            return client.RefundsApi.GetRefundAsync(storeId, chargeId, id, polling, cancellationToken);
        }

        /// <summary>
        /// Updates a refund without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.RefundsApi.UpdateRefund</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Refund> UpdateRefund(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            Models.RefundUpdateRequest body,
            string idempotencyKey = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "UpdateRefund(chargeId, id, body)",
                "UpdateRefund(storeId, chargeId, id, body) on RefundsApi");
            return client.RefundsApi.UpdateRefund(storeId, chargeId, id, body, idempotencyKey);
        }

        /// <summary>
        /// Updates a refund without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Refund>> UpdateRefundAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            Models.RefundUpdateRequest body,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateRefundAsync(chargeId, id, body)",
                "UpdateRefundAsync(storeId, chargeId, id, body) on RefundsApi");
            return client.RefundsApi.UpdateRefundAsync(storeId, chargeId, id, body, idempotencyKey, cancellationToken);
        }

        /// <summary>
        /// Lists a charge's cancels without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.CancelsApi.ListCancels</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.CancelList> ListCancels(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "ListCancels(chargeId)",
                "ListCancels(storeId, chargeId) on CancelsApi");
            return client.CancelsApi.ListCancels(storeId, chargeId, limit, cursor, cursorDirection);
        }

        /// <summary>
        /// Lists a charge's cancels without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.CancelList>> ListCancelsAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListCancelsAsync(chargeId)",
                "ListCancelsAsync(storeId, chargeId) on CancelsApi");
            return client.CancelsApi.ListCancelsAsync(storeId, chargeId, limit, cursor, cursorDirection, cancellationToken);
        }

        /// <summary>
        /// Cancels a charge without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.CancelsApi.CreateCancel</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Cancel> CreateCancel(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            string idempotencyKey = null,
            Models.CancelCreateRequest body = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "CreateCancel(chargeId)",
                "CreateCancel(storeId, chargeId) on CancelsApi");
            return client.CancelsApi.CreateCancel(storeId, chargeId, idempotencyKey, body);
        }

        /// <summary>
        /// Cancels a charge without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Cancel>> CreateCancelAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            string idempotencyKey = null,
            Models.CancelCreateRequest body = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "CreateCancelAsync(chargeId)",
                "CreateCancelAsync(storeId, chargeId) on CancelsApi");
            return client.CancelsApi.CreateCancelAsync(storeId, chargeId, idempotencyKey, body, cancellationToken);
        }

        /// <summary>
        /// Retrieves a cancel without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.CancelsApi.GetCancel</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Cancel> GetCancel(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            bool? polling = false)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "GetCancel(chargeId, id)",
                "GetCancel(storeId, chargeId, id) on CancelsApi");
            return client.CancelsApi.GetCancel(storeId, chargeId, id, polling);
        }

        /// <summary>
        /// Retrieves a cancel without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Cancel>> GetCancelAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            bool? polling = false,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetCancelAsync(chargeId, id)",
                "GetCancelAsync(storeId, chargeId, id) on CancelsApi");
            return client.CancelsApi.GetCancelAsync(storeId, chargeId, id, polling, cancellationToken);
        }

        /// <summary>
        /// Updates a cancel without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.CancelsApi.UpdateCancel</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Cancel> UpdateCancel(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            Models.CancelUpdateRequest body,
            string idempotencyKey = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "UpdateCancel(chargeId, id, body)",
                "UpdateCancel(storeId, chargeId, id, body) on CancelsApi");
            return client.CancelsApi.UpdateCancel(storeId, chargeId, id, body, idempotencyKey);
        }

        /// <summary>
        /// Updates a cancel without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Cancel>> UpdateCancelAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            Models.CancelUpdateRequest body,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateCancelAsync(chargeId, id, body)",
                "UpdateCancelAsync(storeId, chargeId, id, body) on CancelsApi");
            return client.CancelsApi.UpdateCancelAsync(storeId, chargeId, id, body, idempotencyKey, cancellationToken);
        }

        /// <summary>
        /// Lists the store's subscriptions without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.ListStoreSubscriptions</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.SubscriptionList> ListStoreSubscriptions(
            this UnivapayClientSdkClient client,
            string search = null,
            Models.SubscriptionStatus? status = null,
            Models.ChargeMode? mode = null,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "ListStoreSubscriptions()",
                "ListStoreSubscriptions(storeId) on SubscriptionsApi");
            return client.SubscriptionsApi.ListStoreSubscriptions(storeId, search, status, mode, limit, cursor, cursorDirection);
        }

        /// <summary>
        /// Lists the store's subscriptions without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.SubscriptionList>> ListStoreSubscriptionsAsync(
            this UnivapayClientSdkClient client,
            string search = null,
            Models.SubscriptionStatus? status = null,
            Models.ChargeMode? mode = null,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListStoreSubscriptionsAsync()",
                "ListStoreSubscriptionsAsync(storeId) on SubscriptionsApi");
            return client.SubscriptionsApi.ListStoreSubscriptionsAsync(storeId, search, status, mode, limit, cursor, cursorDirection, cancellationToken);
        }

        /// <summary>
        /// Simulates a subscription plan for the store without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.SimulateStoreSubscriptionPlan</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<List<Models.SubscriptionSimulationPayment>> SimulateStoreSubscriptionPlan(
            this UnivapayClientSdkClient client,
            string idempotencyKey = null,
            Models.SubscriptionSimulationRequest body = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "SimulateStoreSubscriptionPlan()",
                "SimulateStoreSubscriptionPlan(storeId) on SubscriptionsApi");
            return client.SubscriptionsApi.SimulateStoreSubscriptionPlan(storeId, idempotencyKey, body);
        }

        /// <summary>
        /// Simulates a subscription plan for the store without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<List<Models.SubscriptionSimulationPayment>>> SimulateStoreSubscriptionPlanAsync(
            this UnivapayClientSdkClient client,
            string idempotencyKey = null,
            Models.SubscriptionSimulationRequest body = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "SimulateStoreSubscriptionPlanAsync()",
                "SimulateStoreSubscriptionPlanAsync(storeId) on SubscriptionsApi");
            return client.SubscriptionsApi.SimulateStoreSubscriptionPlanAsync(storeId, idempotencyKey, body, cancellationToken);
        }

        /// <summary>
        /// Retrieves a subscription without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.GetSubscription</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Subscription> GetSubscription(
            this UnivapayClientSdkClient client,
            Guid id,
            bool? polling = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "GetSubscription(id)",
                "GetSubscription(storeId, id) on SubscriptionsApi");
            return client.SubscriptionsApi.GetSubscription(storeId, id, polling);
        }

        /// <summary>
        /// Retrieves a subscription without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Subscription>> GetSubscriptionAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            bool? polling = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetSubscriptionAsync(id)",
                "GetSubscriptionAsync(storeId, id) on SubscriptionsApi");
            return client.SubscriptionsApi.GetSubscriptionAsync(storeId, id, polling, cancellationToken);
        }

        /// <summary>
        /// Updates a subscription without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.UpdateSubscription</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Subscription> UpdateSubscription(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.SubscriptionUpdateRequest body = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "UpdateSubscription(id)",
                "UpdateSubscription(storeId, id) on SubscriptionsApi");
            return client.SubscriptionsApi.UpdateSubscription(storeId, id, idempotencyKey, body);
        }

        /// <summary>
        /// Updates a subscription without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Subscription>> UpdateSubscriptionAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.SubscriptionUpdateRequest body = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateSubscriptionAsync(id)",
                "UpdateSubscriptionAsync(storeId, id) on SubscriptionsApi");
            return client.SubscriptionsApi.UpdateSubscriptionAsync(storeId, id, idempotencyKey, body, cancellationToken);
        }

        /// <summary>
        /// Cancels a subscription without being given a store id.
        /// </summary>
        /// <remarks>
        /// Unlike its neighbours this returns nothing: the endpoint has no
        /// response body, and the shortcut passes the controller's shape
        /// through unchanged.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static void CancelSubscription(
            this UnivapayClientSdkClient client,
            Guid id)
        {
            var storeId = RequireStoreId(
                client,
                "CancelSubscription(id)",
                "CancelSubscription(storeId, id) on SubscriptionsApi");
            client.SubscriptionsApi.CancelSubscription(storeId, id);
        }

        /// <summary>
        /// Cancels a subscription without being given a store id, asynchronously.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task CancelSubscriptionAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "CancelSubscriptionAsync(id)",
                "CancelSubscriptionAsync(storeId, id) on SubscriptionsApi");
            return client.SubscriptionsApi.CancelSubscriptionAsync(
                storeId, id, cancellationToken);
        }

        /// <summary>
        /// Lists a subscription's payments without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.ListSubscriptionPayments</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.SubscriptionPaymentList> ListSubscriptionPayments(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "ListSubscriptionPayments(subscriptionId)",
                "ListSubscriptionPayments(storeId, subscriptionId) on SubscriptionsApi");
            return client.SubscriptionsApi.ListSubscriptionPayments(storeId, subscriptionId, limit, cursor, cursorDirection);
        }

        /// <summary>
        /// Lists a subscription's payments without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.SubscriptionPaymentList>> ListSubscriptionPaymentsAsync(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListSubscriptionPaymentsAsync(subscriptionId)",
                "ListSubscriptionPaymentsAsync(storeId, subscriptionId) on SubscriptionsApi");
            return client.SubscriptionsApi.ListSubscriptionPaymentsAsync(storeId, subscriptionId, limit, cursor, cursorDirection, cancellationToken);
        }

        /// <summary>
        /// Retrieves one subscription payment without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.GetSubscriptionPayment</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.SubscriptionPayment> GetSubscriptionPayment(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            Guid paymentId)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "GetSubscriptionPayment(subscriptionId, paymentId)",
                "GetSubscriptionPayment(storeId, subscriptionId, paymentId) on SubscriptionsApi");
            return client.SubscriptionsApi.GetSubscriptionPayment(storeId, subscriptionId, paymentId);
        }

        /// <summary>
        /// Retrieves one subscription payment without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.SubscriptionPayment>> GetSubscriptionPaymentAsync(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            Guid paymentId,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetSubscriptionPaymentAsync(subscriptionId, paymentId)",
                "GetSubscriptionPaymentAsync(storeId, subscriptionId, paymentId) on SubscriptionsApi");
            return client.SubscriptionsApi.GetSubscriptionPaymentAsync(storeId, subscriptionId, paymentId, cancellationToken);
        }

        /// <summary>
        /// Updates one subscription payment without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.UpdateSubscriptionPayment</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.SubscriptionPayment> UpdateSubscriptionPayment(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            Guid paymentId,
            Models.SubscriptionPatchPaymentRequest body,
            string idempotencyKey = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "UpdateSubscriptionPayment(subscriptionId, paymentId, body)",
                "UpdateSubscriptionPayment(storeId, subscriptionId, paymentId, body) on SubscriptionsApi");
            return client.SubscriptionsApi.UpdateSubscriptionPayment(storeId, subscriptionId, paymentId, body, idempotencyKey);
        }

        /// <summary>
        /// Updates one subscription payment without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.SubscriptionPayment>> UpdateSubscriptionPaymentAsync(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            Guid paymentId,
            Models.SubscriptionPatchPaymentRequest body,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateSubscriptionPaymentAsync(subscriptionId, paymentId, body)",
                "UpdateSubscriptionPaymentAsync(storeId, subscriptionId, paymentId, body) on SubscriptionsApi");
            return client.SubscriptionsApi.UpdateSubscriptionPaymentAsync(storeId, subscriptionId, paymentId, body, idempotencyKey, cancellationToken);
        }

        /// <summary>
        /// Retrieves a subscription's latest charge without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.GetSubscriptionLatestCharge</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Charge> GetSubscriptionLatestCharge(
            this UnivapayClientSdkClient client,
            Guid subscriptionId)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "GetSubscriptionLatestCharge(subscriptionId)",
                "GetSubscriptionLatestCharge(storeId, subscriptionId) on SubscriptionsApi");
            return client.SubscriptionsApi.GetSubscriptionLatestCharge(storeId, subscriptionId);
        }

        /// <summary>
        /// Retrieves a subscription's latest charge without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Charge>> GetSubscriptionLatestChargeAsync(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetSubscriptionLatestChargeAsync(subscriptionId)",
                "GetSubscriptionLatestChargeAsync(storeId, subscriptionId) on SubscriptionsApi");
            return client.SubscriptionsApi.GetSubscriptionLatestChargeAsync(storeId, subscriptionId, cancellationToken);
        }

        /// <summary>
        /// Lists a subscription's charges without being given a merchant or
        /// store id.
        /// </summary>
        /// <remarks>
        /// The one shortcut whose endpoint is scoped by both ids -- and both are
        /// in the app token, so neither has to be passed. The merchant is
        /// checked first; every app token carries a <c>merchant_id</c>, so that
        /// guard fires only for a token that could not be decoded at all.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no usable <c>merchant_id</c> or
        /// <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.ChargeList> ListSubscriptionCharges(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc)
        {
            // Both guards run before the controller is touched, so neither a
            // missing merchant nor a missing store can reach the request path.
            var merchantId = RequireMerchantId(
                client, SubscriptionChargesShortcut, SubscriptionChargesExplicit);
            var storeId = RequireStoreId(
                client, SubscriptionChargesShortcut, SubscriptionChargesExplicit);
            return client.SubscriptionsApi.ListSubscriptionCharges(
                merchantId, storeId, subscriptionId, limit, cursor, cursorDirection);
        }

        /// <summary>
        /// Lists a subscription's charges without a merchant or store id,
        /// asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no usable <c>merchant_id</c> or
        /// <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.ChargeList>> ListSubscriptionChargesAsync(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            CancellationToken cancellationToken = default)
        {
            var merchantId = RequireMerchantId(
                client, SubscriptionChargesAsyncShortcut, SubscriptionChargesAsyncExplicit);
            var storeId = RequireStoreId(
                client, SubscriptionChargesAsyncShortcut, SubscriptionChargesAsyncExplicit);
            return client.SubscriptionsApi.ListSubscriptionChargesAsync(
                merchantId, storeId, subscriptionId, limit, cursor, cursorDirection,
                cancellationToken);
        }

        /// <summary>
        /// Lists the charges for one subscription payment without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.ListChargesForSubscriptionPayment</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.ChargeList> ListChargesForSubscriptionPayment(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            Guid paymentId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "ListChargesForSubscriptionPayment(subscriptionId, paymentId)",
                "ListChargesForSubscriptionPayment(storeId, subscriptionId, paymentId) on SubscriptionsApi");
            return client.SubscriptionsApi.ListChargesForSubscriptionPayment(storeId, subscriptionId, paymentId, limit, cursor, cursorDirection);
        }

        /// <summary>
        /// Lists the charges for one subscription payment without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.ChargeList>> ListChargesForSubscriptionPaymentAsync(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            Guid paymentId,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListChargesForSubscriptionPaymentAsync(subscriptionId, paymentId)",
                "ListChargesForSubscriptionPaymentAsync(storeId, subscriptionId, paymentId) on SubscriptionsApi");
            return client.SubscriptionsApi.ListChargesForSubscriptionPaymentAsync(storeId, subscriptionId, paymentId, limit, cursor, cursorDirection, cancellationToken);
        }

        /// <summary>
        /// Suspends a subscription without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.SuspendSubscription</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Subscription> SuspendSubscription(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            string idempotencyKey = null,
            Models.SubscriptionSuspendRequest body = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "SuspendSubscription(subscriptionId)",
                "SuspendSubscription(storeId, subscriptionId) on SubscriptionsApi");
            return client.SubscriptionsApi.SuspendSubscription(storeId, subscriptionId, idempotencyKey, body);
        }

        /// <summary>
        /// Suspends a subscription without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Subscription>> SuspendSubscriptionAsync(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            string idempotencyKey = null,
            Models.SubscriptionSuspendRequest body = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "SuspendSubscriptionAsync(subscriptionId)",
                "SuspendSubscriptionAsync(storeId, subscriptionId) on SubscriptionsApi");
            return client.SubscriptionsApi.SuspendSubscriptionAsync(storeId, subscriptionId, idempotencyKey, body, cancellationToken);
        }

        /// <summary>
        /// Resumes a suspended subscription without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.UnsuspendSubscription</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Subscription> UnsuspendSubscription(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            string idempotencyKey = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "UnsuspendSubscription(subscriptionId)",
                "UnsuspendSubscription(storeId, subscriptionId) on SubscriptionsApi");
            return client.SubscriptionsApi.UnsuspendSubscription(storeId, subscriptionId, idempotencyKey);
        }

        /// <summary>
        /// Resumes a suspended subscription without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Subscription>> UnsuspendSubscriptionAsync(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "UnsuspendSubscriptionAsync(subscriptionId)",
                "UnsuspendSubscriptionAsync(storeId, subscriptionId) on SubscriptionsApi");
            return client.SubscriptionsApi.UnsuspendSubscriptionAsync(storeId, subscriptionId, idempotencyKey, cancellationToken);
        }

        /// <summary>
        /// Swaps the transaction token behind a subscription without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.SubscriptionsApi.UpdateSubscriptionToken</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Subscription> UpdateSubscriptionToken(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            Models.SubscriptionPatchTokenRequest body,
            string idempotencyKey = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "UpdateSubscriptionToken(subscriptionId, body)",
                "UpdateSubscriptionToken(storeId, subscriptionId, body) on SubscriptionsApi");
            return client.SubscriptionsApi.UpdateSubscriptionToken(storeId, subscriptionId, body, idempotencyKey);
        }

        /// <summary>
        /// Swaps the transaction token behind a subscription without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Subscription>> UpdateSubscriptionTokenAsync(
            this UnivapayClientSdkClient client,
            Guid subscriptionId,
            Models.SubscriptionPatchTokenRequest body,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateSubscriptionTokenAsync(subscriptionId, body)",
                "UpdateSubscriptionTokenAsync(storeId, subscriptionId, body) on SubscriptionsApi");
            return client.SubscriptionsApi.UpdateSubscriptionTokenAsync(storeId, subscriptionId, body, idempotencyKey, cancellationToken);
        }

        /// <summary>
        /// Polls a refund to a final status without being given a store id.
        /// </summary>
        /// <remarks>
        /// Reads the store from the configured app token and then behaves
        /// exactly like <c>client.RefundsApi.PollRefundAsync</c>. There is deliberately
        /// no synchronous form: the poll helpers have none either.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Refund>> PollRefundAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            int maxAttempts = PollingExtensions.DefaultPollAttempts,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "PollRefundAsync(chargeId, id)",
                "PollRefundAsync(storeId, chargeId, id) on RefundsApi");
            return client.RefundsApi.PollRefundAsync(storeId, chargeId, id, maxAttempts, cancellationToken);
        }

        /// <summary>
        /// Polls a cancel to a final status without being given a store id.
        /// </summary>
        /// <remarks>
        /// Reads the store from the configured app token and then behaves
        /// exactly like <c>client.CancelsApi.PollCancelAsync</c>. There is deliberately
        /// no synchronous form: the poll helpers have none either.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Cancel>> PollCancelAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            int maxAttempts = PollingExtensions.DefaultPollAttempts,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "PollCancelAsync(chargeId, id)",
                "PollCancelAsync(storeId, chargeId, id) on CancelsApi");
            return client.CancelsApi.PollCancelAsync(storeId, chargeId, id, maxAttempts, cancellationToken);
        }

        /// <summary>
        /// Polls a subscription until it leaves 'unverified', without being given a store id.
        /// </summary>
        /// <remarks>
        /// Reads the store from the configured app token and then behaves
        /// exactly like <c>client.SubscriptionsApi.PollSubscriptionAsync</c>. There is deliberately
        /// no synchronous form: the poll helpers have none either.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Subscription>> PollSubscriptionAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            int maxAttempts = PollingExtensions.DefaultPollAttempts,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "PollSubscriptionAsync(id)",
                "PollSubscriptionAsync(storeId, id) on SubscriptionsApi");
            return client.SubscriptionsApi.PollSubscriptionAsync(storeId, id, maxAttempts, cancellationToken);
        }

        /// <summary>
        /// Polls a charge out of its current status without being given a store id.
        /// </summary>
        /// <remarks>
        /// Reads the store from the configured app token and then behaves
        /// exactly like <c>client.ChargesApi.PollChargeAsync</c>. There is deliberately
        /// no synchronous form: the poll helpers have none either.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Charge>> PollChargeAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            int maxAttempts = PollingExtensions.DefaultPollAttempts,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "PollChargeAsync(chargeId)",
                "PollChargeAsync(storeId, chargeId) on ChargesApi");
            return client.ChargesApi.PollChargeAsync(storeId, chargeId, maxAttempts, cancellationToken);
        }


        /// <summary>
        /// Lists the store's charges without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.ChargesApi.ListStoreCharges</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.ChargeList> ListStoreCharges(
            this UnivapayClientSdkClient client,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            string lastFour = null,
            string name = null,
            int? expMonth = null,
            int? expYear = null,
            string from = null,
            string to = null,
            string email = null,
            string phone = null,
            int? amountFrom = null,
            int? amountTo = null,
            string currency = null,
            Models.ModeQuery? mode = null,
            string metadata = null,
            Guid? transactionTokenId = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "ListStoreCharges()",
                "ListStoreCharges(storeId) on ChargesApi");
            return client.ChargesApi.ListStoreCharges(storeId, limit, cursor, cursorDirection, lastFour, name, expMonth, expYear, from, to, email, phone, amountFrom, amountTo, currency, mode, metadata, transactionTokenId);
        }

        /// <summary>
        /// Lists the store's charges without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.ChargeList>> ListStoreChargesAsync(
            this UnivapayClientSdkClient client,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            string lastFour = null,
            string name = null,
            int? expMonth = null,
            int? expYear = null,
            string from = null,
            string to = null,
            string email = null,
            string phone = null,
            int? amountFrom = null,
            int? amountTo = null,
            string currency = null,
            Models.ModeQuery? mode = null,
            string metadata = null,
            Guid? transactionTokenId = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListStoreChargesAsync()",
                "ListStoreChargesAsync(storeId) on ChargesApi");
            return client.ChargesApi.ListStoreChargesAsync(storeId, limit, cursor, cursorDirection, lastFour, name, expMonth, expYear, from, to, email, phone, amountFrom, amountTo, currency, mode, metadata, transactionTokenId, cancellationToken);
        }

        /// <summary>
        /// Updates a charge without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.ChargesApi.UpdateCharge</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.Charge> UpdateCharge(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.ChargeUpdateRequest body = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "UpdateCharge(id)",
                "UpdateCharge(storeId, id) on ChargesApi");
            return client.ChargesApi.UpdateCharge(storeId, id, idempotencyKey, body);
        }

        /// <summary>
        /// Updates a charge without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.Charge>> UpdateChargeAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.ChargeUpdateRequest body = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateChargeAsync(id)",
                "UpdateChargeAsync(storeId, id) on ChargesApi");
            return client.ChargesApi.UpdateChargeAsync(storeId, id, idempotencyKey, body, cancellationToken);
        }

        /// <summary>
        /// Captures an authorized charge without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.ChargesApi.CaptureCharge</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<object> CaptureCharge(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.ChargeCaptureRequest body = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "CaptureCharge(id)",
                "CaptureCharge(storeId, id) on ChargesApi");
            return client.ChargesApi.CaptureCharge(storeId, id, idempotencyKey, body);
        }

        /// <summary>
        /// Captures an authorized charge without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<object>> CaptureChargeAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.ChargeCaptureRequest body = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "CaptureChargeAsync(id)",
                "CaptureChargeAsync(storeId, id) on ChargesApi");
            return client.ChargesApi.CaptureChargeAsync(storeId, id, idempotencyKey, body, cancellationToken);
        }

        /// <summary>
        /// Retrieves a charge's issuer token without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.ChargesApi.GetChargeIssuerToken</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.IssuerToken> GetChargeIssuerToken(
            this UnivapayClientSdkClient client,
            Guid id)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "GetChargeIssuerToken(id)",
                "GetChargeIssuerToken(storeId, id) on ChargesApi");
            return client.ChargesApi.GetChargeIssuerToken(storeId, id);
        }

        /// <summary>
        /// Retrieves a charge's issuer token without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.IssuerToken>> GetChargeIssuerTokenAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetChargeIssuerTokenAsync(id)",
                "GetChargeIssuerTokenAsync(storeId, id) on ChargesApi");
            return client.ChargesApi.GetChargeIssuerTokenAsync(storeId, id, cancellationToken);
        }

        /// <summary>
        /// Retrieves a charge's 3-D Secure issuer token without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.ChargesApi.GetChargeThreeDsIssuerToken</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.ThreeDsIssuerToken> GetChargeThreeDsIssuerToken(
            this UnivapayClientSdkClient client,
            Guid id)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "GetChargeThreeDsIssuerToken(id)",
                "GetChargeThreeDsIssuerToken(storeId, id) on ChargesApi");
            return client.ChargesApi.GetChargeThreeDsIssuerToken(storeId, id);
        }

        /// <summary>
        /// Retrieves a charge's 3-D Secure issuer token without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.ThreeDsIssuerToken>> GetChargeThreeDsIssuerTokenAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetChargeThreeDsIssuerTokenAsync(id)",
                "GetChargeThreeDsIssuerTokenAsync(storeId, id) on ChargesApi");
            return client.ChargesApi.GetChargeThreeDsIssuerTokenAsync(storeId, id, cancellationToken);
        }

        /// <summary>
        /// Lists a charge's bank transfer ledgers without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.ChargesApi.ListBankTransferLedgers</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.BankTransferLedgerList> ListBankTransferLedgers(
            this UnivapayClientSdkClient client,
            Guid id)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "ListBankTransferLedgers(id)",
                "ListBankTransferLedgers(storeId, id) on ChargesApi");
            return client.ChargesApi.ListBankTransferLedgers(storeId, id);
        }

        /// <summary>
        /// Lists a charge's bank transfer ledgers without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.BankTransferLedgerList>> ListBankTransferLedgersAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListBankTransferLedgersAsync(id)",
                "ListBankTransferLedgersAsync(storeId, id) on ChargesApi");
            return client.ChargesApi.ListBankTransferLedgersAsync(storeId, id, cancellationToken);
        }

        /// <summary>
        /// Files a customs declaration for a charge without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.ChargesApi.CreateCustomsDeclaration</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.CustomsDeclarationWebhookData> CreateCustomsDeclaration(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Models.CustomsDeclarationCreateRequest body,
            string idempotencyKey = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "CreateCustomsDeclaration(chargeId, body)",
                "CreateCustomsDeclaration(storeId, chargeId, body) on ChargesApi");
            return client.ChargesApi.CreateCustomsDeclaration(storeId, chargeId, body, idempotencyKey);
        }

        /// <summary>
        /// Files a customs declaration for a charge without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.CustomsDeclarationWebhookData>> CreateCustomsDeclarationAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Models.CustomsDeclarationCreateRequest body,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "CreateCustomsDeclarationAsync(chargeId, body)",
                "CreateCustomsDeclarationAsync(storeId, chargeId, body) on ChargesApi");
            return client.ChargesApi.CreateCustomsDeclarationAsync(storeId, chargeId, body, idempotencyKey, cancellationToken);
        }

        /// <summary>
        /// Retrieves a customs declaration without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.ChargesApi.GetCustomsDeclaration</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.CustomsDeclarationWebhookData> GetCustomsDeclaration(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            bool? polling = false)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "GetCustomsDeclaration(chargeId, id)",
                "GetCustomsDeclaration(storeId, chargeId, id) on ChargesApi");
            return client.ChargesApi.GetCustomsDeclaration(storeId, chargeId, id, polling);
        }

        /// <summary>
        /// Retrieves a customs declaration without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.CustomsDeclarationWebhookData>> GetCustomsDeclarationAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            bool? polling = false,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetCustomsDeclarationAsync(chargeId, id)",
                "GetCustomsDeclarationAsync(storeId, chargeId, id) on ChargesApi");
            return client.ChargesApi.GetCustomsDeclarationAsync(storeId, chargeId, id, polling, cancellationToken);
        }

        /// <summary>
        /// Updates a customs declaration without being given a store id.
        /// </summary>
        /// <remarks>
        /// The endpoint is scoped to a store, which callers would otherwise
        /// have to persist -- but a store-level app token already carries one,
        /// so this reads it from the configured token and then behaves exactly
        /// like <c>client.ChargesApi.PatchCustomsDeclaration</c>.
        /// </remarks>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// before any request is built.
        /// </exception>
        public static ApiResponse<Models.CustomsDeclarationWebhookData> PatchCustomsDeclaration(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            Models.CustomsDeclarationPatchRequest body,
            string idempotencyKey = null)
        {
            // Guard first, controller second: C# evaluates the receiver before
            // the arguments, so the inline form would touch the controller even
            // on the failure path.
            var storeId = RequireStoreId(
                client,
                "PatchCustomsDeclaration(chargeId, id, body)",
                "PatchCustomsDeclaration(storeId, chargeId, id, body) on ChargesApi");
            return client.ChargesApi.PatchCustomsDeclaration(storeId, chargeId, id, body, idempotencyKey);
        }

        /// <summary>
        /// Updates a customs declaration without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the configured token carries no <c>store_id</c> claim. Thrown
        /// synchronously, before anything is scheduled.
        /// </exception>
        public static Task<ApiResponse<Models.CustomsDeclarationWebhookData>> PatchCustomsDeclarationAsync(
            this UnivapayClientSdkClient client,
            Guid chargeId,
            Guid id,
            Models.CustomsDeclarationPatchRequest body,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "PatchCustomsDeclarationAsync(chargeId, id, body)",
                "PatchCustomsDeclarationAsync(storeId, chargeId, id, body) on ChargesApi");
            return client.ChargesApi.PatchCustomsDeclarationAsync(storeId, chargeId, id, body, idempotencyKey, cancellationToken);
        }


        /// <summary>
        /// Lists the store's transaction tokens without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.TransactionTokenList> ListStoreTransactionTokens(
            this UnivapayClientSdkClient client,
            string search = null,
            Guid? customerId = null,
            Models.TransactionTokenListType? type = null,
            Models.ModeQuery? mode = null,
            Models.TransactionTokenActiveFilter? active = Models.TransactionTokenActiveFilter.Active,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc)
        {
            var storeId = RequireStoreId(
                client,
                "ListStoreTransactionTokens(search, customerId)",
                "ListStoreTransactionTokens(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.ListStoreTransactionTokens(storeId, search, customerId, type, mode, active, limit, cursor, cursorDirection);
        }

        /// <summary>
        /// Lists the store's transaction tokens without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.TransactionTokenList>> ListStoreTransactionTokensAsync(
            this UnivapayClientSdkClient client,
            string search = null,
            Guid? customerId = null,
            Models.TransactionTokenListType? type = null,
            Models.ModeQuery? mode = null,
            Models.TransactionTokenActiveFilter? active = Models.TransactionTokenActiveFilter.Active,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListStoreTransactionTokensAsync(search, customerId)",
                "ListStoreTransactionTokensAsync(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.ListStoreTransactionTokensAsync(storeId, search, customerId, type, mode, active, limit, cursor, cursorDirection, cancellationToken);
        }

        /// <summary>
        /// Retrieves a transaction token without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.Containers.TransactionToken> GetTransactionToken(
            this UnivapayClientSdkClient client,
            Guid id,
            bool? polling = null)
        {
            var storeId = RequireStoreId(
                client,
                "GetTransactionToken(id, polling)",
                "GetTransactionToken(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.GetTransactionToken(storeId, id, polling);
        }

        /// <summary>
        /// Retrieves a transaction token without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.Containers.TransactionToken>> GetTransactionTokenAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            bool? polling = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetTransactionTokenAsync(id, polling)",
                "GetTransactionTokenAsync(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.GetTransactionTokenAsync(storeId, id, polling, cancellationToken);
        }

        /// <summary>
        /// Updates a transaction token without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.Containers.TransactionToken> UpdateTransactionToken(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.TransactionTokenUpdateRequest body = null)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateTransactionToken(id, idempotencyKey)",
                "UpdateTransactionToken(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.UpdateTransactionToken(storeId, id, idempotencyKey, body);
        }

        /// <summary>
        /// Updates a transaction token without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.Containers.TransactionToken>> UpdateTransactionTokenAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.TransactionTokenUpdateRequest body = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateTransactionTokenAsync(id, idempotencyKey)",
                "UpdateTransactionTokenAsync(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.UpdateTransactionTokenAsync(storeId, id, idempotencyKey, body, cancellationToken);
        }

        /// <summary>
        /// Deletes a transaction token without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static void DeleteTransactionToken(
            this UnivapayClientSdkClient client,
            Guid id)
        {
            var storeId = RequireStoreId(
                client,
                "DeleteTransactionToken(id)",
                "DeleteTransactionToken(storeId, ...) on TransactionTokensApi");
            client.TransactionTokensApi.DeleteTransactionToken(storeId, id);
        }

        /// <summary>
        /// Deletes a transaction token without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task DeleteTransactionTokenAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "DeleteTransactionTokenAsync(id)",
                "DeleteTransactionTokenAsync(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.DeleteTransactionTokenAsync(storeId, id, cancellationToken);
        }

        /// <summary>
        /// Enables 3-D Secure on a transaction token without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.Containers.TransactionToken> EnableTokenThreeDs(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.EnableTokenThreeDsRequest body = null)
        {
            var storeId = RequireStoreId(
                client,
                "EnableTokenThreeDs(id, idempotencyKey)",
                "EnableTokenThreeDs(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.EnableTokenThreeDs(storeId, id, idempotencyKey, body);
        }

        /// <summary>
        /// Enables 3-D Secure on a transaction token without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.Containers.TransactionToken>> EnableTokenThreeDsAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            string idempotencyKey = null,
            Models.EnableTokenThreeDsRequest body = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "EnableTokenThreeDsAsync(id, idempotencyKey)",
                "EnableTokenThreeDsAsync(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.EnableTokenThreeDsAsync(storeId, id, idempotencyKey, body, cancellationToken);
        }

        /// <summary>
        /// Disables 3-D Secure on a transaction token without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.Containers.TransactionToken> DisableTokenThreeDs(
            this UnivapayClientSdkClient client,
            Guid id)
        {
            var storeId = RequireStoreId(
                client,
                "DisableTokenThreeDs(id)",
                "DisableTokenThreeDs(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.DisableTokenThreeDs(storeId, id);
        }

        /// <summary>
        /// Disables 3-D Secure on a transaction token without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.Containers.TransactionToken>> DisableTokenThreeDsAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "DisableTokenThreeDsAsync(id)",
                "DisableTokenThreeDsAsync(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.DisableTokenThreeDsAsync(storeId, id, cancellationToken);
        }

        /// <summary>
        /// Retrieves a token's 3-D Secure issuer token without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.ThreeDsIssuerToken> GetTokenThreeDsIssuerToken(
            this UnivapayClientSdkClient client,
            Guid id)
        {
            var storeId = RequireStoreId(
                client,
                "GetTokenThreeDsIssuerToken(id)",
                "GetTokenThreeDsIssuerToken(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.GetTokenThreeDsIssuerToken(storeId, id);
        }

        /// <summary>
        /// Retrieves a token's 3-D Secure issuer token without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.ThreeDsIssuerToken>> GetTokenThreeDsIssuerTokenAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetTokenThreeDsIssuerTokenAsync(id)",
                "GetTokenThreeDsIssuerTokenAsync(storeId, ...) on TransactionTokensApi");
            return client.TransactionTokensApi.GetTokenThreeDsIssuerTokenAsync(storeId, id, cancellationToken);
        }

        /// <summary>
        /// Lists the store's webhooks without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.WebhookList> ListWebhooks(
            this UnivapayClientSdkClient client,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            Models.WebhookActiveFilter? active = null)
        {
            var storeId = RequireStoreId(
                client,
                "ListWebhooks(limit, cursor)",
                "ListWebhooks(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.ListWebhooks(storeId, limit, cursor, cursorDirection, active);
        }

        /// <summary>
        /// Lists the store's webhooks without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.WebhookList>> ListWebhooksAsync(
            this UnivapayClientSdkClient client,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            Models.WebhookActiveFilter? active = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListWebhooksAsync(limit, cursor)",
                "ListWebhooksAsync(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.ListWebhooksAsync(storeId, limit, cursor, cursorDirection, active, cancellationToken);
        }

        /// <summary>
        /// Creates a webhook without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.Webhook> CreateWebhook(
            this UnivapayClientSdkClient client,
            Models.WebhookCreateRequest body,
            string idempotencyKey = null)
        {
            var storeId = RequireStoreId(
                client,
                "CreateWebhook(body, idempotencyKey)",
                "CreateWebhook(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.CreateWebhook(storeId, body, idempotencyKey);
        }

        /// <summary>
        /// Creates a webhook without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.Webhook>> CreateWebhookAsync(
            this UnivapayClientSdkClient client,
            Models.WebhookCreateRequest body,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "CreateWebhookAsync(body, idempotencyKey)",
                "CreateWebhookAsync(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.CreateWebhookAsync(storeId, body, idempotencyKey, cancellationToken);
        }

        /// <summary>
        /// Retrieves a webhook without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.Webhook> GetWebhook(
            this UnivapayClientSdkClient client,
            Guid id)
        {
            var storeId = RequireStoreId(
                client,
                "GetWebhook(id)",
                "GetWebhook(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.GetWebhook(storeId, id);
        }

        /// <summary>
        /// Retrieves a webhook without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.Webhook>> GetWebhookAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "GetWebhookAsync(id)",
                "GetWebhookAsync(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.GetWebhookAsync(storeId, id, cancellationToken);
        }

        /// <summary>
        /// Updates a webhook without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.Webhook> UpdateWebhook(
            this UnivapayClientSdkClient client,
            Guid id,
            Models.WebhookUpdateRequest body,
            string idempotencyKey = null)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateWebhook(id, body)",
                "UpdateWebhook(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.UpdateWebhook(storeId, id, body, idempotencyKey);
        }

        /// <summary>
        /// Updates a webhook without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.Webhook>> UpdateWebhookAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            Models.WebhookUpdateRequest body,
            string idempotencyKey = null,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "UpdateWebhookAsync(id, body)",
                "UpdateWebhookAsync(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.UpdateWebhookAsync(storeId, id, body, idempotencyKey, cancellationToken);
        }

        /// <summary>
        /// Deletes a webhook without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static void DeleteWebhook(
            this UnivapayClientSdkClient client,
            Guid id)
        {
            var storeId = RequireStoreId(
                client,
                "DeleteWebhook(id)",
                "DeleteWebhook(storeId, ...) on WebhooksApi");
            client.WebhooksApi.DeleteWebhook(storeId, id);
        }

        /// <summary>
        /// Deletes a webhook without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task DeleteWebhookAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "DeleteWebhookAsync(id)",
                "DeleteWebhookAsync(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.DeleteWebhookAsync(storeId, id, cancellationToken);
        }

        /// <summary>
        /// Lists a webhook's events without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.WebhookEventList> ListWebhookEvents(
            this UnivapayClientSdkClient client,
            Guid id,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc)
        {
            var storeId = RequireStoreId(
                client,
                "ListWebhookEvents(id, limit)",
                "ListWebhookEvents(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.ListWebhookEvents(storeId, id, limit, cursor, cursorDirection);
        }

        /// <summary>
        /// Lists a webhook's events without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.WebhookEventList>> ListWebhookEventsAsync(
            this UnivapayClientSdkClient client,
            Guid id,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListWebhookEventsAsync(id, limit)",
                "ListWebhookEventsAsync(storeId, ...) on WebhooksApi");
            return client.WebhooksApi.ListWebhookEventsAsync(storeId, id, limit, cursor, cursorDirection, cancellationToken);
        }

        /// <summary>
        /// Lists the store's transaction history without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.TransactionHistoryList> ListStoreTransactionHistory(
            this UnivapayClientSdkClient client,
            Models.TransactionHistoryMode? mode = null,
            string shortId = null,
            string from = null,
            string to = null,
            Models.TransactionHistoryStatus? status = null,
            Models.TransactionHistoryType? type = null,
            string search = null,
            string email = null,
            Guid? id = null,
            string metadata = null,
            string cardExp = null,
            string cardLastFour = null,
            string cardholder = null,
            List<string> cardBrand = null,
            List<string> brand = null,
            List<string> brands = null,
            string currency = null,
            Models.TransactionHistoryServiceProvider? serviceProvider = null,
            List<Models.TransactionHistoryServiceProvider> serviceProviders = null,
            string gatewayTransactionId = null,
            List<Models.BankTransferPaymentStatus> bankTransferPaymentStatuses = null,
            string bankTransferLatestDepositDateFrom = null,
            string bankTransferLatestDepositDateTo = null,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc)
        {
            var storeId = RequireStoreId(
                client,
                "ListStoreTransactionHistory(mode, shortId)",
                "ListStoreTransactionHistory(storeId, ...) on TransactionHistoryApi");
            return client.TransactionHistoryApi.ListStoreTransactionHistory(storeId, mode, shortId, from, to, status, type, search, email, id, metadata, cardExp, cardLastFour, cardholder, cardBrand, brand, brands, currency, serviceProvider, serviceProviders, gatewayTransactionId, bankTransferPaymentStatuses, bankTransferLatestDepositDateFrom, bankTransferLatestDepositDateTo, limit, cursor, cursorDirection);
        }

        /// <summary>
        /// Lists the store's transaction history without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.TransactionHistoryList>> ListStoreTransactionHistoryAsync(
            this UnivapayClientSdkClient client,
            Models.TransactionHistoryMode? mode = null,
            string shortId = null,
            string from = null,
            string to = null,
            Models.TransactionHistoryStatus? status = null,
            Models.TransactionHistoryType? type = null,
            string search = null,
            string email = null,
            Guid? id = null,
            string metadata = null,
            string cardExp = null,
            string cardLastFour = null,
            string cardholder = null,
            List<string> cardBrand = null,
            List<string> brand = null,
            List<string> brands = null,
            string currency = null,
            Models.TransactionHistoryServiceProvider? serviceProvider = null,
            List<Models.TransactionHistoryServiceProvider> serviceProviders = null,
            string gatewayTransactionId = null,
            List<Models.BankTransferPaymentStatus> bankTransferPaymentStatuses = null,
            string bankTransferLatestDepositDateFrom = null,
            string bankTransferLatestDepositDateTo = null,
            int? limit = 10,
            Guid? cursor = null,
            Models.CursorDirectionQuery? cursorDirection = Models.CursorDirectionQuery.Desc,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "ListStoreTransactionHistoryAsync(mode, shortId)",
                "ListStoreTransactionHistoryAsync(storeId, ...) on TransactionHistoryApi");
            return client.TransactionHistoryApi.ListStoreTransactionHistoryAsync(storeId, mode, shortId, from, to, status, type, search, email, id, metadata, cardExp, cardLastFour, cardholder, cardBrand, brand, brands, currency, serviceProvider, serviceProviders, gatewayTransactionId, bankTransferPaymentStatuses, bankTransferLatestDepositDateFrom, bankTransferLatestDepositDateTo, limit, cursor, cursorDirection, cancellationToken);
        }

        /// <summary>
        /// Creates a customer id for the store without being given a store id.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim.
        /// </exception>
        public static ApiResponse<Models.CreateCustomerIdResponse> CreateCustomerId(
            this UnivapayClientSdkClient client,
            Models.CreateCustomerIdRequest body)
        {
            var storeId = RequireStoreId(
                client,
                "CreateCustomerId(body)",
                "CreateCustomerId(storeId, ...) on StoresApi");
            return client.StoresApi.CreateCustomerId(storeId, body);
        }

        /// <summary>
        /// Creates a customer id for the store without being given a store id. Asynchronously.
        /// </summary>
        /// <returns>The controller's response, untouched.</returns>
        /// <exception cref="InvalidOperationException">
        /// When the token carries no <c>store_id</c> claim. Thrown synchronously.
        /// </exception>
        public static Task<ApiResponse<Models.CreateCustomerIdResponse>> CreateCustomerIdAsync(
            this UnivapayClientSdkClient client,
            Models.CreateCustomerIdRequest body,
            CancellationToken cancellationToken = default)
        {
            var storeId = RequireStoreId(
                client,
                "CreateCustomerIdAsync(body)",
                "CreateCustomerIdAsync(storeId, ...) on StoresApi");
            return client.StoresApi.CreateCustomerIdAsync(storeId, body, cancellationToken);
        }

    }
}
