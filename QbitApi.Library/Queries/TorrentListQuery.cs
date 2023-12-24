using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace QbitApi.Library.Queries
{
    public class TorrentListQuery
    {
        public TorrentListFilter? Filter { get; set; }
        public string? Category { get; set; }
        public string? Tag { get; set; }
        public string? Sort { get; set; }
        public bool Reverse { get; set; }
        public int? Limit { get; set; }
        public int? Offset { get; set; }
        public string? Hashes { get; set; }

        public override string ToString()
        {
            var paramValues = HttpUtility.ParseQueryString(string.Empty);

            paramValues.Add("filter", Filter?.GetEnumMemberValue());
            paramValues.Add("category", Category);
            paramValues.Add("tag", Tag);
            paramValues.Add("sort", Sort);
            paramValues.Add("reverse", Reverse.ToString());
            paramValues.Add("limit", Limit?.ToString());
            paramValues.Add("offset", Offset?.ToString());
            paramValues.Add("hashes", Hashes);

            return paramValues?.ToString() ?? "";
        }

    }
}
