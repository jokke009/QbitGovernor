using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace QbitApi.Library
{
    public static class Enums
    {
        public static string GetEnumMemberValue<T>(this T enumValue) where T : Enum
        {
            var memberInfo = typeof(T).GetMember(enumValue.ToString());
            var attribute = Attribute.GetCustomAttribute(memberInfo[0], typeof(EnumMemberAttribute)) as EnumMemberAttribute;

            return attribute?.Value ?? enumValue.ToString();
        }
    }

    public enum TorrentListFilter
    {
        [EnumMember(Value = "all")]
        All,

        [EnumMember(Value = "downloading")]
        Downloading,

        [EnumMember(Value = "seeding")]
        Seeding,

        [EnumMember(Value = "completed")]
        Completed,

        [EnumMember(Value = "paused")]
        Paused,

        [EnumMember(Value = "active")]
        Active,

        [EnumMember(Value = "inactive")]
        Inactive,

        [EnumMember(Value = "resumed")]
        Resumed,

        [EnumMember(Value = "stalled")]
        Stalled,

        [EnumMember(Value = "stalled_uploading")]
        StalledUploading,

        [EnumMember(Value = "stalled_downloading")]
        StalledDownloading,

        [EnumMember(Value = "errored")]
        Errored
    }


}
