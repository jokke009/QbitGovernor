using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using QbitApi.Library;

namespace QbitApi.Library.Queries
{
    public class TorrentContentsQuery
    {
        public string? Hash { get; set; }
        public List<int>? Indexes { get; set; }

        public override string ToString()
        {
            var paramValues = HttpUtility.ParseQueryString(string.Empty);

            paramValues.Add("hash", Hash);
            
            if(Indexes != null)
            {
                string indexesString = string.Join("|", Indexes);
                paramValues.Add("indexes", indexesString);
            }

            

            return paramValues?.ToString() ?? "";
        }

    }
}
