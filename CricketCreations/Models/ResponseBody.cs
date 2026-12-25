using System;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace CricketCreations.Models
{
    /// <summary>
    /// Represent the ResponseBody class.
    /// </summary>
    public class ResponseBody<T>
    {
        private readonly T _t;
        private readonly string _type;
        private readonly int? _count;

        /// <summary>
        /// Perform the ResponseBody operation.
        /// </summary>
        public ResponseBody(T typ, string s, int? cnt)
        {
            _t = typ;
            _type = s;
            _count = cnt;
        }

        /// <summary>
        /// Represent the Id value.
        /// </summary>
        public string Id
        {
            get
            {
                Type tp = _t.GetType();
                PropertyInfo prop = tp.GetProperty("Id");
                string val = prop != null && prop.GetValue(_t) != null ? prop.GetValue(_t).ToString() : null;
                return val;
            }
        }

        /// <summary>
        /// Represent the Type value.
        /// </summary>
        public string Type
        {
            get
            {
                return _type ?? typeof(T).ToString();
            }
        }

        /// <summary>
        /// Represent the Meta value.
        /// </summary>
        public object Meta
        {
            get
            {
                return new
                {
                    total = _count,
                };
            }
        }

        /// <summary>
        /// Represent the Data value.
        /// </summary>
        public T Data
        {
            get
            {
                return _t;
            }
        }

        /// <summary>
        /// Gets or sets Errors.
        /// </summary>
        public T Errors { get; set; }

        /// <summary>
        /// Serializes this response body as indented JSON.
        /// </summary>
        /// <returns>The serialized JSON response.</returns>
        public string GetJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.Indented, new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
            });
        }
    }
}
