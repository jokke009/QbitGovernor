using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QbitApi.Library
{
public enum TorrentListFilter
    {
        all, 
        downloading, 
        seeding, 
        completed, 
        paused, 
        active, 
        inactive, 
        resumed, 
        stalled, 
        stalled_uploading, 
        stalled_downloading, 
        errored
    }
}
