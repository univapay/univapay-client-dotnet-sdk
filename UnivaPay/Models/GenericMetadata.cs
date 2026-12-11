// <copyright file="GenericMetadata.cs" company="APIMatic">
// UnivaPay
//
// This file was automatically generated for Univapay by APIMATIC v3.0 ( https://www.apimatic.io ).
// </copyright>
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnivaPay.Models.Containers;
using UnivaPay.Utilities;

namespace UnivaPay.Models
{
    /// <summary>
    /// GenericMetadata.
    /// </summary>
    public class GenericMetadata
    {
        [JsonExtensionData]
        private readonly IDictionary<string, JToken> additionalProperties;

        private readonly IEnumerable<string> propertyName;

        /// <summary>
        /// Get or set the value associated with the specified key in the AdditionalProperties dictionary.
        /// </summary>
        /// <param name="key">The key of the value to get or set. This must be a valid key that is not reserved for internal properties.</param>
        /// <returns>The GenericMetadataValue value associated with the specified key in the AdditionalProperties dictionary.</returns>
        /// <exception cref="System.ArgumentNullException">
        /// Thrown when <paramref name="key"/> is null or an empty string.
        /// </exception>
        /// <exception cref="System.ArgumentException">
        /// Thrown when the specified <paramref name="key"/> conflicts with an internal property of the object.
        /// </exception>
        /// <exception cref="KeyNotFoundException">
        /// Thrown when the specified <paramref name="key"/> does not exist in the AdditionalProperties dictionary.
        /// </exception>
        [IndexerName("AdditionalPropertiesIndexer")]
        public GenericMetadataValue this[string key]
        {
            get => additionalProperties.GetValue<GenericMetadataValue>(key);
            set => additionalProperties.SetValue(key, value, propertyName);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GenericMetadata"/> class.
        /// </summary>
        public GenericMetadata()
        {
            this.additionalProperties = new Dictionary<string, JToken>();
            this.propertyName = this.GetPropertyNames();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GenericMetadata"/> class.
        /// </summary>
        /// <param name="orderId">order_id.</param>
        /// <param name="univapayName">univapay-name.</param>
        /// <param name="univapayPhoneNumber">univapay-phone-number.</param>
        public GenericMetadata(
            GenericMetadataValue orderId = null,
            GenericMetadataValue univapayName = null,
            GenericMetadataValue univapayPhoneNumber = null)
        {
            this.additionalProperties = new Dictionary<string, JToken>();
            this.propertyName = this.GetPropertyNames();
            this.OrderId = orderId;
            this.UnivapayName = univapayName;
            this.UnivapayPhoneNumber = univapayPhoneNumber;
        }

        /// <summary>
        /// Allowed values for metadata properties. Values may be a string, number, boolean, null, or an array of any of the above — but not a nested object; the server rejects metadata whose direct property values are JSON objects.
        /// </summary>
        [JsonProperty("order_id", NullValueHandling = NullValueHandling.Ignore)]
        public GenericMetadataValue OrderId { get; set; }

        /// <summary>
        /// Allowed values for metadata properties. Values may be a string, number, boolean, null, or an array of any of the above — but not a nested object; the server rejects metadata whose direct property values are JSON objects.
        /// </summary>
        [JsonProperty("univapay-name", NullValueHandling = NullValueHandling.Ignore)]
        public GenericMetadataValue UnivapayName { get; set; }

        /// <summary>
        /// Allowed values for metadata properties. Values may be a string, number, boolean, null, or an array of any of the above — but not a nested object; the server rejects metadata whose direct property values are JSON objects.
        /// </summary>
        [JsonProperty("univapay-phone-number", NullValueHandling = NullValueHandling.Ignore)]
        public GenericMetadataValue UnivapayPhoneNumber { get; set; }

        /// <inheritdoc/>
        public override string ToString()
        {
            var toStringOutput = new List<string>();
            this.ToString(toStringOutput);
            return $"GenericMetadata : ({string.Join(", ", toStringOutput)})";
        }

        /// <summary>
        /// ToString overload.
        /// </summary>
        /// <param name="toStringOutput">List of strings.</param>
        protected void ToString(List<string> toStringOutput)
        {
            toStringOutput.Add($"OrderId = {(this.OrderId == null ? "null" : this.OrderId.ToString())}");
            toStringOutput.Add($"UnivapayName = {(this.UnivapayName == null ? "null" : this.UnivapayName.ToString())}");
            toStringOutput.Add($"UnivapayPhoneNumber = {(this.UnivapayPhoneNumber == null ? "null" : this.UnivapayPhoneNumber.ToString())}");

            additionalProperties?
                .Select(kvp => $"[{kvp.Key}] = {this[kvp.Key]}")
                .ToList()
                .ForEach(toStringOutput.Add);
        }
    }
}