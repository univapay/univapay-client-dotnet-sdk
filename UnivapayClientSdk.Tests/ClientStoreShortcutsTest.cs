// Custom test (not auto-generated): pins the store-scoped convenience calls on
// UnivapayClientSdkClient for Refunds, Cancels and Subscriptions -- the
// shortcuts that read the store id from the configured App Token instead of
// making the caller pass (and persist) one.
//
// client.GetCharge(chargeId) was the first of these and has its own file,
// ClientGetChargeTest, which spells out the contract in prose. This file holds
// that same contract to the other fifty shortcuts, and is written as one
// table rather than twenty-six near-identical fixtures so that a new shortcut
// is one row, and so that no shortcut can quietly be given weaker coverage than
// its neighbours.
//
// Two things are guarded, exactly as in ClientGetChargeTest.
//
// First the *guard*: when the configured token carries no usable store_id, the
// call must fail before a request is built. Interpolating a missing id would
// send /stores/00000000-.../... -- a confusing 4xx instead of a clear
// client-side failure -- so the failure cases assert not just the throw but
// that no request was ever built.
//
// Second the *delegation*: on the happy path the ids resolved from the token
// must reach the request path. The controllers are sealed, so -- as in
// ClientGetChargeTest -- the seam is the SDK's own HttpCallback, and delegation
// is observed through the URL it captures before the request is sent. Those
// rows need the mock server and are skipped without one.
//
// ListSubscriptionCharges is the one shortcut whose endpoint is scoped by both
// a merchant and a store, so it is the only one that resolves two ids and the
// only one with a merchant-guard case of its own.
//
// The Poll* shortcuts exist only as *Async, because the Poll* helpers they
// delegate to have no synchronous form. PollShortcutsHaveNoSynchronousForm pins
// that asymmetry so it reads as a decision rather than an oversight. (Java is
// the mirror image: there the poll helpers are blocking-only.)
//
// Everything is synthetic -- no real credential.
//
// This table mirrors clientStoreShortcuts.test.ts; keep the rows aligned when
// porting to the remaining SDKs.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using NUnit.Framework;
using UnivaPay.Authentication;
using UnivaPay.Http.Client;
using UnivaPay.Http.Request;

namespace UnivaPay
{
    [TestFixture]
    public class ClientStoreShortcutsTest
    {
        private const string MerchantId = "11ec8e24-0ecf-2c5a-923c-331b915dc311";
        private const string StoreId = "11ec8e24-b133-6c68-b54d-971717202e9b";
        private const string ChargeId = "11ec8e24-c5f5-6f2e-b9b0-1f4d3c6a9e10";
        private const string RefundId = "11ec8e24-d1a0-7b3f-8c21-2e5f4d7b0a22";
        private const string CancelId = "11ec8e24-e2b1-8c40-9d32-3f605e8c1b33";
        private const string SubscriptionId = "11ec8e24-f3c2-9d51-ae43-406f1f9d2c44";
        private const string PaymentId = "11ec8e24-04d3-ae62-bf54-5170209e3d55";

        private static readonly Guid Charge = Guid.Parse(ChargeId);
        private static readonly Guid Refund = Guid.Parse(RefundId);
        private static readonly Guid Cancel = Guid.Parse(CancelId);
        private static readonly Guid Subscription = Guid.Parse(SubscriptionId);
        private static readonly Guid Payment = Guid.Parse(PaymentId);
        private const string CustomsId = "11ec8e24-15e4-bf73-c065-628131af4e66";
        private static readonly Guid Customs = Guid.Parse(CustomsId);
        private const string TokenId = "11ec8e24-3706-d195-e287-84a353c16088";
        private static readonly Guid Token = Guid.Parse(TokenId);
        private const string WebhookId = "11ec8e24-4817-e2a6-f398-95b464d27199";
        private static readonly Guid Webhook = Guid.Parse(WebhookId);

        private sealed class UrlCatcher : HttpCallback
        {
            public string Url { get; private set; }

            public override void OnBeforeRequest(HttpRequest request)
            {
                Url = request.QueryUrl;
            }
        }

        private static string Base64Url(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        /// <summary>Builds a JWT carrying claims. Header and signature are inert.</summary>
        private static string Jwt(object claims)
        {
            return Base64Url("{\"alg\":\"HS256\",\"typ\":\"JWT\"}")
                + "." + Base64Url(JsonConvert.SerializeObject(claims)) + ".c2ln";
        }

        private static string StoreToken =>
            Jwt(new { merchant_id = MerchantId, store_id = StoreId });

        private static string MerchantToken => Jwt(new { merchant_id = MerchantId });

        private static string NonUuidStoreToken =>
            Jwt(new { merchant_id = MerchantId, store_id = "store-1" });

        /// <summary>A store scope with no merchant -- only the two-guard row notices.</summary>
        private static string StoreOnlyToken => Jwt(new { store_id = StoreId });

        private static UnivapayClientSdkClient ClientWith(string jwtToken, HttpCallback callback)
        {
            var builder = new UnivapayClientSdkClient.Builder();
            if (jwtToken != null)
            {
                builder.BearerAuthCredentials(
                    new BearerAuthModel.Builder("not-a-real-secret", jwtToken).Build());
            }

            if (callback != null)
            {
                builder.HttpCallback(callback);
            }

            var baseUrl = System.Environment.GetEnvironmentVariable("BASE_URL");
            if (baseUrl != null)
            {
                builder.BaseUrl(baseUrl);
            }

            return builder.Build();
        }

        /// <summary>
        /// One row of the table.
        /// </summary>
        /// <remarks>
        /// <c>Path</c> is the fragment the built URL must contain -- it carries
        /// the ids the shortcut resolved from the token and the caller never
        /// passed. <c>Sync</c> is null for the Poll* rows, whose helpers expose
        /// no synchronous form. Both delegates block, so the URL is captured
        /// before the assertion runs.
        /// </remarks>
        public sealed class Shortcut
        {
            public string Label { get; set; }

            public string Path { get; set; }

            public Action<UnivapayClientSdkClient> Sync { get; set; }

            public Action<UnivapayClientSdkClient> Async { get; set; }

            public override string ToString() => Label;
        }

        private static string StorePath => "/stores/" + StoreId;

        private static string ChargePath => StorePath + "/charges/" + ChargeId;

        private static string SubPath => StorePath + "/subscriptions/" + SubscriptionId;

        private static string TokenPath => StorePath + "/tokens/" + TokenId;

        private static string WebhookPath => StorePath + "/webhooks/" + WebhookId;

        /// <summary>Blocks on a task so the request completes before assertions.</summary>
        private static void Wait(System.Threading.Tasks.Task task)
        {
            task.GetAwaiter().GetResult();
        }

        public static IEnumerable<Shortcut> Shortcuts()
        {
            // -- Refunds ------------------------------------------------------
            yield return new Shortcut
            {
                Label = "ListRefunds", Path = ChargePath + "/refunds",
                Sync = c => c.ListRefunds(Charge),
                Async = c => Wait(c.ListRefundsAsync(Charge)),
            };
            yield return new Shortcut
            {
                Label = "CreateRefund", Path = ChargePath + "/refunds",
                Sync = c => c.CreateRefund(Charge, new Models.RefundCreateRequest()),
                Async = c => Wait(c.CreateRefundAsync(Charge, new Models.RefundCreateRequest())),
            };
            yield return new Shortcut
            {
                Label = "GetRefund", Path = ChargePath + "/refunds/" + RefundId,
                Sync = c => c.GetRefund(Charge, Refund),
                Async = c => Wait(c.GetRefundAsync(Charge, Refund)),
            };
            yield return new Shortcut
            {
                Label = "UpdateRefund", Path = ChargePath + "/refunds/" + RefundId,
                Sync = c => c.UpdateRefund(Charge, Refund, new Models.RefundUpdateRequest()),
                Async = c => Wait(c.UpdateRefundAsync(
                    Charge, Refund, new Models.RefundUpdateRequest())),
            };
            yield return new Shortcut
            {
                Label = "PollRefund", Path = ChargePath + "/refunds/" + RefundId,
                Sync = null,
                Async = c => Wait(c.PollRefundAsync(Charge, Refund, 1)),
            };

            // -- Cancels ------------------------------------------------------
            yield return new Shortcut
            {
                Label = "ListCancels", Path = ChargePath + "/cancels",
                Sync = c => c.ListCancels(Charge),
                Async = c => Wait(c.ListCancelsAsync(Charge)),
            };
            yield return new Shortcut
            {
                Label = "CreateCancel", Path = ChargePath + "/cancels",
                Sync = c => c.CreateCancel(Charge),
                Async = c => Wait(c.CreateCancelAsync(Charge)),
            };
            yield return new Shortcut
            {
                Label = "GetCancel", Path = ChargePath + "/cancels/" + CancelId,
                Sync = c => c.GetCancel(Charge, Cancel),
                Async = c => Wait(c.GetCancelAsync(Charge, Cancel)),
            };
            yield return new Shortcut
            {
                Label = "UpdateCancel", Path = ChargePath + "/cancels/" + CancelId,
                Sync = c => c.UpdateCancel(Charge, Cancel, new Models.CancelUpdateRequest()),
                Async = c => Wait(c.UpdateCancelAsync(
                    Charge, Cancel, new Models.CancelUpdateRequest())),
            };
            yield return new Shortcut
            {
                Label = "PollCancel", Path = ChargePath + "/cancels/" + CancelId,
                Sync = null,
                Async = c => Wait(c.PollCancelAsync(Charge, Cancel, 1)),
            };

            // -- Subscriptions ------------------------------------------------
            yield return new Shortcut
            {
                Label = "ListStoreSubscriptions", Path = StorePath + "/subscriptions",
                Sync = c => c.ListStoreSubscriptions(),
                Async = c => Wait(c.ListStoreSubscriptionsAsync()),
            };
            yield return new Shortcut
            {
                Label = "SimulateStoreSubscriptionPlan",
                Path = StorePath + "/subscriptions/simulate_plan",
                Sync = c => c.SimulateStoreSubscriptionPlan(),
                Async = c => Wait(c.SimulateStoreSubscriptionPlanAsync()),
            };
            yield return new Shortcut
            {
                Label = "GetSubscription", Path = SubPath,
                Sync = c => c.GetSubscription(Subscription),
                Async = c => Wait(c.GetSubscriptionAsync(Subscription)),
            };
            yield return new Shortcut
            {
                Label = "UpdateSubscription", Path = SubPath,
                Sync = c => c.UpdateSubscription(Subscription),
                Async = c => Wait(c.UpdateSubscriptionAsync(Subscription)),
            };
            yield return new Shortcut
            {
                Label = "CancelSubscription", Path = SubPath,
                Sync = c => c.CancelSubscription(Subscription),
                Async = c => Wait(c.CancelSubscriptionAsync(Subscription)),
            };
            yield return new Shortcut
            {
                Label = "ListSubscriptionPayments", Path = SubPath + "/payments",
                Sync = c => c.ListSubscriptionPayments(Subscription),
                Async = c => Wait(c.ListSubscriptionPaymentsAsync(Subscription)),
            };
            yield return new Shortcut
            {
                Label = "GetSubscriptionPayment", Path = SubPath + "/payments/" + PaymentId,
                Sync = c => c.GetSubscriptionPayment(Subscription, Payment),
                Async = c => Wait(c.GetSubscriptionPaymentAsync(Subscription, Payment)),
            };
            yield return new Shortcut
            {
                Label = "UpdateSubscriptionPayment", Path = SubPath + "/payments/" + PaymentId,
                Sync = c => c.UpdateSubscriptionPayment(
                    Subscription, Payment, new Models.SubscriptionPatchPaymentRequest()),
                Async = c => Wait(c.UpdateSubscriptionPaymentAsync(
                    Subscription, Payment, new Models.SubscriptionPatchPaymentRequest())),
            };
            yield return new Shortcut
            {
                Label = "GetSubscriptionLatestCharge", Path = SubPath + "/charges/latest",
                Sync = c => c.GetSubscriptionLatestCharge(Subscription),
                Async = c => Wait(c.GetSubscriptionLatestChargeAsync(Subscription)),
            };
            // The only endpoint scoped by merchant *and* store, so the only row
            // whose expected path starts with a merchant id.
            yield return new Shortcut
            {
                Label = "ListSubscriptionCharges",
                Path = "/merchants/" + MerchantId + StorePath
                    + "/subscriptions/" + SubscriptionId + "/charges",
                Sync = c => c.ListSubscriptionCharges(Subscription),
                Async = c => Wait(c.ListSubscriptionChargesAsync(Subscription)),
            };
            yield return new Shortcut
            {
                Label = "ListChargesForSubscriptionPayment",
                Path = SubPath + "/payments/" + PaymentId + "/charges",
                Sync = c => c.ListChargesForSubscriptionPayment(Subscription, Payment),
                Async = c => Wait(c.ListChargesForSubscriptionPaymentAsync(
                    Subscription, Payment)),
            };
            yield return new Shortcut
            {
                Label = "SuspendSubscription", Path = SubPath + "/suspend",
                Sync = c => c.SuspendSubscription(Subscription),
                Async = c => Wait(c.SuspendSubscriptionAsync(Subscription)),
            };
            yield return new Shortcut
            {
                Label = "UnsuspendSubscription", Path = SubPath + "/unsuspend",
                Sync = c => c.UnsuspendSubscription(Subscription),
                Async = c => Wait(c.UnsuspendSubscriptionAsync(Subscription)),
            };
            yield return new Shortcut
            {
                Label = "UpdateSubscriptionToken", Path = SubPath + "/token",
                Sync = c => c.UpdateSubscriptionToken(
                    Subscription, new Models.SubscriptionPatchTokenRequest()),
                Async = c => Wait(c.UpdateSubscriptionTokenAsync(
                    Subscription, new Models.SubscriptionPatchTokenRequest())),
            };
            yield return new Shortcut
            {
                Label = "PollSubscription", Path = SubPath,
                Sync = null,
                Async = c => Wait(c.PollSubscriptionAsync(Subscription, 1)),
            };

            // -- Charges ------------------------------------------------------
            // Charges are otherwise out of scope here -- GetCharge already had
            // its shortcut -- but leaving PollCharge as the one poll helper
            // without one would be a gap callers would trip over.
            // -- Charges (remaining store-scoped operations) ------------------
            yield return new Shortcut
            {
                Label = "ListStoreCharges", Path = StorePath + "/charges",
                Sync = c => c.ListStoreCharges(),
                Async = c => Wait(c.ListStoreChargesAsync()),
            };
            yield return new Shortcut
            {
                Label = "UpdateCharge", Path = ChargePath,
                Sync = c => c.UpdateCharge(Charge),
                Async = c => Wait(c.UpdateChargeAsync(Charge)),
            };
            yield return new Shortcut
            {
                Label = "CaptureCharge", Path = ChargePath + "/capture",
                Sync = c => c.CaptureCharge(Charge),
                Async = c => Wait(c.CaptureChargeAsync(Charge)),
            };
            yield return new Shortcut
            {
                Label = "GetChargeIssuerToken", Path = ChargePath + "/issuer_token",
                Sync = c => c.GetChargeIssuerToken(Charge),
                Async = c => Wait(c.GetChargeIssuerTokenAsync(Charge)),
            };
            yield return new Shortcut
            {
                Label = "GetChargeThreeDsIssuerToken",
                Path = ChargePath + "/three_ds/issuer_token",
                Sync = c => c.GetChargeThreeDsIssuerToken(Charge),
                Async = c => Wait(c.GetChargeThreeDsIssuerTokenAsync(Charge)),
            };
            yield return new Shortcut
            {
                Label = "ListBankTransferLedgers",
                Path = ChargePath + "/bank_transfer_ledgers",
                Sync = c => c.ListBankTransferLedgers(Charge),
                Async = c => Wait(c.ListBankTransferLedgersAsync(Charge)),
            };
            yield return new Shortcut
            {
                Label = "CreateCustomsDeclaration", Path = ChargePath + "/customs",
                Sync = c => c.CreateCustomsDeclaration(
                    Charge, new Models.CustomsDeclarationCreateRequest()),
                Async = c => Wait(c.CreateCustomsDeclarationAsync(
                    Charge, new Models.CustomsDeclarationCreateRequest())),
            };
            yield return new Shortcut
            {
                Label = "GetCustomsDeclaration",
                Path = ChargePath + "/customs/" + CustomsId,
                Sync = c => c.GetCustomsDeclaration(Charge, Customs),
                Async = c => Wait(c.GetCustomsDeclarationAsync(Charge, Customs)),
            };
            yield return new Shortcut
            {
                Label = "PatchCustomsDeclaration",
                Path = ChargePath + "/customs/" + CustomsId,
                Sync = c => c.PatchCustomsDeclaration(
                    Charge, Customs, new Models.CustomsDeclarationPatchRequest()),
                Async = c => Wait(c.PatchCustomsDeclarationAsync(
                    Charge, Customs, new Models.CustomsDeclarationPatchRequest())),
            };

            yield return new Shortcut
            {
                Label = "ListStoreTransactionTokens", Path = StorePath + "/tokens",
                Sync = c => c.ListStoreTransactionTokens(),
                Async = c => Wait(c.ListStoreTransactionTokensAsync()),
            };
            yield return new Shortcut
            {
                Label = "GetTransactionToken", Path = TokenPath,
                Sync = c => c.GetTransactionToken(Token),
                Async = c => Wait(c.GetTransactionTokenAsync(Token)),
            };
            yield return new Shortcut
            {
                Label = "UpdateTransactionToken", Path = TokenPath,
                Sync = c => c.UpdateTransactionToken(Token),
                Async = c => Wait(c.UpdateTransactionTokenAsync(Token)),
            };
            yield return new Shortcut
            {
                Label = "DeleteTransactionToken", Path = TokenPath,
                Sync = c => c.DeleteTransactionToken(Token),
                Async = c => Wait(c.DeleteTransactionTokenAsync(Token)),
            };
            yield return new Shortcut
            {
                Label = "EnableTokenThreeDs", Path = TokenPath + "/three_ds",
                Sync = c => c.EnableTokenThreeDs(Token),
                Async = c => Wait(c.EnableTokenThreeDsAsync(Token)),
            };
            yield return new Shortcut
            {
                Label = "DisableTokenThreeDs", Path = TokenPath + "/three_ds",
                Sync = c => c.DisableTokenThreeDs(Token),
                Async = c => Wait(c.DisableTokenThreeDsAsync(Token)),
            };
            yield return new Shortcut
            {
                Label = "GetTokenThreeDsIssuerToken", Path = TokenPath + "/three_ds/issuer_token",
                Sync = c => c.GetTokenThreeDsIssuerToken(Token),
                Async = c => Wait(c.GetTokenThreeDsIssuerTokenAsync(Token)),
            };
            yield return new Shortcut
            {
                Label = "ListWebhooks", Path = StorePath + "/webhooks",
                Sync = c => c.ListWebhooks(),
                Async = c => Wait(c.ListWebhooksAsync()),
            };
            yield return new Shortcut
            {
                Label = "CreateWebhook", Path = StorePath + "/webhooks",
                Sync = c => c.CreateWebhook(new Models.WebhookCreateRequest()),
                Async = c => Wait(c.CreateWebhookAsync(new Models.WebhookCreateRequest())),
            };
            yield return new Shortcut
            {
                Label = "GetWebhook", Path = WebhookPath,
                Sync = c => c.GetWebhook(Webhook),
                Async = c => Wait(c.GetWebhookAsync(Webhook)),
            };
            yield return new Shortcut
            {
                Label = "UpdateWebhook", Path = WebhookPath,
                Sync = c => c.UpdateWebhook(Webhook, new Models.WebhookUpdateRequest()),
                Async = c => Wait(c.UpdateWebhookAsync(Webhook, new Models.WebhookUpdateRequest())),
            };
            yield return new Shortcut
            {
                Label = "DeleteWebhook", Path = WebhookPath,
                Sync = c => c.DeleteWebhook(Webhook),
                Async = c => Wait(c.DeleteWebhookAsync(Webhook)),
            };
            yield return new Shortcut
            {
                Label = "ListWebhookEvents", Path = WebhookPath + "/events",
                Sync = c => c.ListWebhookEvents(Webhook),
                Async = c => Wait(c.ListWebhookEventsAsync(Webhook)),
            };
            yield return new Shortcut
            {
                Label = "ListStoreTransactionHistory", Path = StorePath + "/transaction_history",
                Sync = c => c.ListStoreTransactionHistory(),
                Async = c => Wait(c.ListStoreTransactionHistoryAsync()),
            };
            yield return new Shortcut
            {
                Label = "CreateCustomerId", Path = StorePath + "/create_customer_id",
                Sync = c => c.CreateCustomerId(new Models.CreateCustomerIdRequest()),
                Async = c => Wait(c.CreateCustomerIdAsync(new Models.CreateCustomerIdRequest())),
            };
            yield return new Shortcut
            {
                Label = "PollCharge", Path = ChargePath,
                Sync = null,
                Async = c => Wait(c.PollChargeAsync(Charge, 1)),
            };
        }

        [Test]
        public void CoversEveryShortcutExactlyOnce()
        {
            // A duplicated row would silently halve another shortcut's coverage.
            var labels = Shortcuts().Select(s => s.Label).ToList();

            Assert.That(labels.Distinct().Count(), Is.EqualTo(labels.Count),
                "a row is duplicated");
            Assert.That(labels.Count, Is.EqualTo(50), "the table looks truncated");
        }

        // -- Delegation. These build a real request, so they need the mock server.

        [TestCaseSource(nameof(Shortcuts))]
        public void DelegatesWithTheIdsFromTheToken(Shortcut shortcut)
        {
            Assume.That(System.Environment.GetEnvironmentVariable("BASE_URL"), Is.Not.Null);
            if (shortcut.Sync == null)
            {
                Assert.Pass("no synchronous form; the async row covers this");
            }

            var catcher = new UrlCatcher();
            var client = ClientWith(StoreToken, catcher);

            // The response is irrelevant here: OnBeforeRequest has already
            // captured the URL by the time the mock server answers, so a 4xx on
            // an empty body cannot mask what this asserts.
            IgnoringResponse(shortcut.Sync, client);

            Assert.That(catcher.Url, Is.Not.Null, shortcut.Label + " built no request");
            Assert.That(catcher.Url, Does.Contain(shortcut.Path));
        }

        [TestCaseSource(nameof(Shortcuts))]
        public void AsyncFormsAlsoDelegateWithTheIdsFromTheToken(Shortcut shortcut)
        {
            Assume.That(System.Environment.GetEnvironmentVariable("BASE_URL"), Is.Not.Null);

            var catcher = new UrlCatcher();
            var client = ClientWith(StoreToken, catcher);

            IgnoringResponse(shortcut.Async, client);

            Assert.That(catcher.Url, Is.Not.Null, shortcut.Label + "Async built no request");
            Assert.That(catcher.Url, Does.Contain(shortcut.Path));
        }

        // -- The guard. No request is built, so no mock server is needed. ------

        [TestCaseSource(nameof(Shortcuts))]
        public void RejectsATokenWithNoUsableStore(Shortcut shortcut)
        {
            // Both tokens carry a merchant, so every shortcut -- including the
            // two-guard one -- reaches the *store* guard.
            foreach (var token in new[] { MerchantToken, NonUuidStoreToken })
            {
                foreach (var call in Forms(shortcut))
                {
                    var catcher = new UrlCatcher();
                    var client = ClientWith(token, catcher);

                    var error = Assert.Throws<InvalidOperationException>(
                        () => call(client), shortcut.Label + " did not throw");

                    Assert.That(error.Message, Does.Contain("store-level App Token"));
                    // The guard builds every message from the caller's own
                    // signature, so a shortcut that forgot to identify itself
                    // would leave the user guessing which of fifty failed.
                    Assert.That(error.Message, Does.Contain(shortcut.Label));
                    Assert.That(error.Message, Does.Contain("with an explicit store id"));
                    // The guard runs before the controller is even reached, so a
                    // missing id can never be interpolated into the path.
                    Assert.That(catcher.Url, Is.Null,
                        shortcut.Label + " built a request anyway");
                }
            }
        }

        [TestCaseSource(nameof(Shortcuts))]
        public void RejectsATokenWithNoUsableIdsAtAll(Shortcut shortcut)
        {
            // No merchant either. ListSubscriptionCharges checks the merchant
            // first, so for that one row this surfaces the merchant message
            // rather than the store one -- both are correct, and both must still
            // fail before a request is built.
            foreach (var token in new[] { "not.a-jwt", null })
            {
                foreach (var call in Forms(shortcut))
                {
                    var catcher = new UrlCatcher();
                    var client = ClientWith(token, catcher);

                    var error = Assert.Throws<InvalidOperationException>(() => call(client));

                    Assert.That(error.Message, Does.Contain("App Token"));
                    Assert.That(catcher.Url, Is.Null);
                }
            }
        }

        [TestCaseSource(nameof(Shortcuts))]
        public void NeverPutsTheCredentialInTheMessage(Shortcut shortcut)
        {
            foreach (var call in Forms(shortcut))
            {
                var client = ClientWith(MerchantToken, null);

                var error = Assert.Throws<InvalidOperationException>(() => call(client));

                // The credential and its claims must never reach an exception
                // message or a log -- checked on every shortcut, not a sampled
                // one, because each is a separate call site that could have
                // composed its own message.
                Assert.That(error.Message, Does.Not.Contain(MerchantToken));
                Assert.That(error.Message, Does.Not.Contain(MerchantId));
                Assert.That(error.Message, Does.Not.Contain(StoreId));
            }
        }

        // -- The one shortcut scoped by merchant and store ---------------------

        [Test]
        public void ListSubscriptionChargesRejectsATokenWithNoMerchant()
        {
            var catcher = new UrlCatcher();
            var client = ClientWith(StoreOnlyToken, catcher);

            var sync = Assert.Throws<InvalidOperationException>(
                () => client.ListSubscriptionCharges(Subscription));
            var async = Assert.Throws<InvalidOperationException>(
                () => client.ListSubscriptionChargesAsync(Subscription));

            Assert.That(sync.Message, Does.Contain("merchant"));
            Assert.That(async.Message, Does.Contain("merchant"));
            Assert.That(catcher.Url, Is.Null, "built a request without a merchant id");
            Assert.That(sync.Message, Does.Not.Contain(StoreOnlyToken));
            Assert.That(sync.Message, Does.Not.Contain(MerchantId));
            Assert.That(sync.Message, Does.Not.Contain(StoreId));
        }

        // -- The deliberate asymmetry ------------------------------------------

        [Test]
        public void PollShortcutsHaveNoSynchronousForm()
        {
            // The Poll* helpers exist only as *Async, so the shortcuts match
            // them. Pinned here so the absence reads as a decision rather than
            // an oversight. Java is the mirror image: blocking-only there.
            var names = typeof(AppJwtExtensions)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Select(m => m.Name)
                .ToList();

            foreach (var name in new[]
                { "PollCharge", "PollRefund", "PollCancel", "PollSubscription" })
            {
                Assert.That(names, Does.Not.Contain(name), "unexpected synchronous " + name);
                Assert.That(names, Does.Contain(name + "Async"), "missing " + name + "Async");
            }
        }

        // -- Helpers -----------------------------------------------------------

        /// <summary>The forms a row exposes: the sync one when it has one, plus the async one.</summary>
        private static IEnumerable<Action<UnivapayClientSdkClient>> Forms(Shortcut shortcut)
        {
            if (shortcut.Sync != null)
            {
                yield return shortcut.Sync;
            }

            yield return shortcut.Async;
        }

        /// <summary>Runs a call for its request URL alone, discarding what the server says.</summary>
        private static void IgnoringResponse(
            Action<UnivapayClientSdkClient> call, UnivapayClientSdkClient client)
        {
            try
            {
                call(client);
            }
            catch (Exception)
            {
                // An error response is fine: the URL was captured before sending.
            }
        }
    }
}
