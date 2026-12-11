// <copyright file="TokenEvent.cs" company="APIMatic">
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
    /// TokenEvent.
    /// </summary>

    [JsonConverter(typeof(StringEnumConverter))]
    public enum TokenEvent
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
        ///`recurring_token_deleted` event.
        /// RecurringTokenDeleted.
        /// </summary>
        [EnumMember(Value = "recurring_token_deleted")]
        RecurringTokenDeleted
    }
}