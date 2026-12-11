// <copyright file="CancelReason.cs" company="APIMatic">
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
    /// CancelReason.
    /// </summary>

    [JsonConverter(typeof(StringEnumConverter))]
    public enum CancelReason
    {
        /// <summary>
        /// Expired.
        /// </summary>
        [EnumMember(Value = "expired")]
        Expired,

        /// <summary>
        /// CustomerRequest.
        /// </summary>
        [EnumMember(Value = "customer_request")]
        CustomerRequest
    }
}