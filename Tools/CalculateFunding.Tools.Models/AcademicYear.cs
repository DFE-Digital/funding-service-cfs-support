using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace CalculateFunding.Models.Specs
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum PeriodType
    {
        AcademicYear,
        CalendarYear,
        Custom
    }
    public class Period 
    {
        [JsonProperty("id")]
        public string Id { get; set; }
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("periodType")]
        public PeriodType PeriodType { get; set; }

        [JsonProperty("startDate")]
        public DateTimeOffset StartDate { get; set; }
        [JsonProperty("endDate")]
        public DateTimeOffset EndDate { get; set; }
    }
}