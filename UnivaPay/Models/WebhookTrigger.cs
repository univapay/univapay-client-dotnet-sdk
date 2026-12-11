// <copyright file="WebhookTrigger.cs" company="APIMatic">
// UnivaPay
//
// This file was automatically generated for Univapay by APIMATIC v3.0 ( https://www.apimatic.io ).
// </copyright>
using APIMatic.Core.Utilities.Converters;
using Newtonsoft.Json;
using System.Runtime.Serialization;

namespace UnivaPay.Models
{
    /// <summary>
    /// WebhookTrigger.
    /// </summary>

    [JsonConverter(typeof(StringEnumConverter))]
    public enum WebhookTrigger
    {
        /// <summary>
        ///`token_created` event.
        /// TokenCreated.
        /// </summary>
        [EnumMember(Value = "token_created")]
        TokenCreated,

        /// <summary>
        ///`token_updated` event.
        /// TokenUpdated.
        /// </summary>
        [EnumMember(Value = "token_updated")]
        TokenUpdated,

        /// <summary>
        ///`token_three_ds_updated` event.
        /// TokenThreeDSUpdated.
        /// </summary>
        [EnumMember(Value = "token_three_ds_updated")]
        TokenThreeDSUpdated,

        /// <summary>
        ///`token_cvv_auth_updated` event.
        /// TokenCvvAuthUpdated.
        /// </summary>
        [EnumMember(Value = "token_cvv_auth_updated")]
        TokenCvvAuthUpdated,

        /// <summary>
        ///`token_cvv_auth_check_updated` event.
        /// TokenCvvAuthCheckUpdated.
        /// </summary>
        [EnumMember(Value = "token_cvv_auth_check_updated")]
        TokenCvvAuthCheckUpdated,

        /// <summary>
        ///`token_replaced` event.
        /// TokenReplaced.
        /// </summary>
        [EnumMember(Value = "token_replaced")]
        TokenReplaced,

        /// <summary>
        ///`charge_updated` event.
        /// ChargeUpdated.
        /// </summary>
        [EnumMember(Value = "charge_updated")]
        ChargeUpdated,

        /// <summary>
        ///`charge_finished` event.
        /// ChargeFinished.
        /// </summary>
        [EnumMember(Value = "charge_finished")]
        ChargeFinished,

        /// <summary>
        ///`refund_finished` event.
        /// RefundFinished.
        /// </summary>
        [EnumMember(Value = "refund_finished")]
        RefundFinished,

        /// <summary>
        ///`cancel_finished` event.
        /// CancelFinished.
        /// </summary>
        [EnumMember(Value = "cancel_finished")]
        CancelFinished,

        /// <summary>
        ///`customs_declaration_finished` event.
        /// CustomsDeclarationFinished.
        /// </summary>
        [EnumMember(Value = "customs_declaration_finished")]
        CustomsDeclarationFinished,

        /// <summary>
        ///`recurring_token_deleted` event.
        /// RecurringTokenDeleted.
        /// </summary>
        [EnumMember(Value = "recurring_token_deleted")]
        RecurringTokenDeleted,

        /// <summary>
        ///`bank_transfer_status_updated` event.
        /// BankTransferStatusUpdated.
        /// </summary>
        [EnumMember(Value = "bank_transfer_status_updated")]
        BankTransferStatusUpdated,

        /// <summary>
        ///`subscription_created` event.
        /// SubscriptionCreated.
        /// </summary>
        [EnumMember(Value = "subscription_created")]
        SubscriptionCreated,

        /// <summary>
        ///`subscription_payment` event.
        /// SubscriptionPayment.
        /// </summary>
        [EnumMember(Value = "subscription_payment")]
        SubscriptionPayment,

        /// <summary>
        ///`subscription_completed` event.
        /// SubscriptionCompleted.
        /// </summary>
        [EnumMember(Value = "subscription_completed")]
        SubscriptionCompleted,

        /// <summary>
        ///`subscription_failure` event.
        /// SubscriptionFailure.
        /// </summary>
        [EnumMember(Value = "subscription_failure")]
        SubscriptionFailure,

        /// <summary>
        ///`subscription_canceled` event.
        /// SubscriptionCanceled.
        /// </summary>
        [EnumMember(Value = "subscription_canceled")]
        SubscriptionCanceled,

        /// <summary>
        ///`subscription_suspended` event.
        /// SubscriptionSuspended.
        /// </summary>
        [EnumMember(Value = "subscription_suspended")]
        SubscriptionSuspended
    }
}