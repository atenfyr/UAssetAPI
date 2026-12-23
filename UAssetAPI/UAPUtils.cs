using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.UnrealTypes;

namespace UAssetAPI
{
    public static class UAPUtils
    {
        /// <summary>
        /// Current version of UAssetAPI (major.minor.patch + suffix). Suffixed with "d" in debug configurations and "x" in experimental release configurations.
        /// </summary>
        public static string APIVersion
        {
            get
            {
                string res = typeof(PropertyData).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;

#if RELEASEX
                res += "x";
#elif DEBUG || DEBUGVERBOSE || DEBUGTRACING
                res += "d";
#endif

                return res;
            }
        }

        /// <summary>
        /// Display agent for UAssetAPI.
        /// </summary>
        public static string DisplayVersion
        {
            get
            {
                return "UAssetAPI v" + APIVersion + (string.IsNullOrEmpty(UAPUtils.CurrentCommit) ? string.Empty : (" (" + UAPUtils.CurrentCommit + ")"));
            }
        }

        /// <summary>
        /// The Git commit associated with this build of UAssetAPI.
        /// </summary>
        public static string CurrentCommit
        {
            get
            {
                if (!_commitAssigned) MainSerializer.InitializeCurrentCommit();
                return _currentCommit;
            }
        }

        internal static bool _commitAssigned = false;
        internal static string _currentCommit = string.Empty;

        public static string SerializeJson(object obj, bool isFormatted)
        {
            return JsonConvert.SerializeObject(obj, isFormatted ? Formatting.Indented : Formatting.None, UAsset.jsonSettings);
        }

        public static List<T> FindAllInstances<T>(object parent) where T : class
        {
            HashSet<object> yaExplorado = new HashSet<object>();
            List<T> res = new List<T>();

            FindAllInstances(parent, yaExplorado, res);

            return res;
        }

        private static void FindAllInstances<T>(object value, HashSet<object> yaExplorado, List<T> res) where T : class
        {
            if (value == null) return;
            if (yaExplorado.Contains(value)) return;

            yaExplorado.Add(value);

            if (value is IEnumerable enumerable)
            {
                foreach (object item in enumerable)
                {
                    FindAllInstances<T>(item, yaExplorado, res);
                }
            }
            else
            {
                if (value is T match) res.Add(match);

                PropertyInfo[] properties = value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.GetProperty);
                foreach (PropertyInfo property in properties)
                {
                    if (property.GetIndexParameters().Length > 0) continue;
                    if (value is PropertyData && (property.Name == "PropertyType" || property.Name == "HasCustomStructSerialization")) continue;
                    FindAllInstances<T>(property.GetValue(value, null), yaExplorado, res);
                }

                FieldInfo[] fields = value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                foreach (FieldInfo field in fields)
                {
                    FindAllInstances<T>(field.GetValue(value), yaExplorado, res);
                }
            }
        }

        public static T Clamp<T>(T val, T min, T max) where T : IComparable<T>
        {
            if (val.CompareTo(min) < 0) return min;
            else if (val.CompareTo(max) > 0) return max;
            else return val;
        }

        public static FieldInfo[] GetOrderedFields<T>()
        {
            return GetOrderedFields(typeof(T));
        }

        public static FieldInfo[] GetOrderedFields(Type t)
        {
            return t.GetFields().Where(fld => fld.IsDefined(typeof(DisplayIndexOrderAttribute), true)).OrderBy(fld => ((DisplayIndexOrderAttribute[])fld.GetCustomAttributes(typeof(DisplayIndexOrderAttribute), true))[0].DisplayingIndex).ToArray();
        }

        public static MemberInfo[] GetOrderedMembers<T>()
        {
            return GetOrderedMembers(typeof(T));
        }

        public static MemberInfo[] GetOrderedMembers(Type t)
        {
            return t.GetMembers().Where(fld => fld.IsDefined(typeof(DisplayIndexOrderAttribute), true)).OrderBy(fld => ((DisplayIndexOrderAttribute[])fld.GetCustomAttributes(typeof(DisplayIndexOrderAttribute), true))[0].DisplayingIndex).Where(x => x.MemberType == MemberTypes.Field || x.MemberType == MemberTypes.Property).ToArray();
        }

        // BEGIN NON-MIT LICENSED SECTION //

        // THE FOLLOWING METHODS ARE ADAPTED FROM STACK OVERFLOW ANSWERS!
        // THEY ARE NOT LICENSED UNDER MIT. SEE COMMENTS FOR FURTHER INFORMATION

        // CC BY-SA 3.0 (https://creativecommons.org/licenses/by-sa/3.0/deed.en)
        // This code is copyrighted by StackOverflow user "EJHewy" https://stackoverflow.com/users/ejhewy
        // Minor changes were made to this source code from the original. No warranties are given. See the original license text for more information.
        // https://stackoverflow.com/a/33446914
        public static object GetValue(this MemberInfo memberInfo, object forObject)
        {
            switch (memberInfo.MemberType)
            {
                case MemberTypes.Field:
                    return ((FieldInfo)memberInfo).GetValue(forObject);
                case MemberTypes.Property:
                    return ((PropertyInfo)memberInfo).GetValue(forObject);
                default:
                    throw new NotImplementedException();
            }
        }
        public static void SetValue(this MemberInfo memberInfo, object forObject, object forVal)
        {
            switch (memberInfo.MemberType)
            {
                case MemberTypes.Field:
                    ((FieldInfo)memberInfo).SetValue(forObject, forVal);
                    break;
                case MemberTypes.Property:
                    ((PropertyInfo)memberInfo).SetValue(forObject, forVal);
                    break;
                default:
                    throw new NotImplementedException();
            }
        }

        // END NON-MIT LICENSED SECTION //

        public static FString GetImportNameReferenceWithoutZero(int j, UAsset asset)
        {
            FString refer = new FPackageIndex(j).ToImport(asset).ObjectName.Value;
            if (!asset.ContainsNameReference(refer)) return refer;
            return asset.GetNameReferenceWithoutZero(asset.SearchNameReference(refer));
        }

        public static uint[] InterpretAsGuidAndConvertToUnsignedInts(this string value)
        {
            Guid res = value.Trim().ConvertToGUID();
            return res.ToUnsignedInts();
        }

        public static int LastNthIndexOf(this string str, string val, int n)
        {
            if (string.IsNullOrEmpty(str) || string.IsNullOrEmpty(val) || n <= 0) return -1;

            int index = str.Length;
            for (int i = 0; i < n; i++)
            {
                index = str.LastIndexOf(val, index - 1);
                if (index == -1) return -1;
            }
            return index;
        }

        // adapted from UAssetGUI - see NOTICE.md
        public static byte[] ConvertStringToByteArray(this string val)
        {
            if (string.IsNullOrWhiteSpace(val)) return Array.Empty<byte>();
            string[] rawStringArr = val.Split(' ');
            byte[] byteArr = new byte[rawStringArr.Length];
            for (int i = 0; i < rawStringArr.Length; i++) byteArr[i] = Convert.ToByte(rawStringArr[i], 16);
            return byteArr;
        }

        public static uint[] ToUnsignedInts(this Guid value)
        {
            byte[] vals = value.ToByteArray();
            uint[] res = new uint[4];
            res[0] = BitConverter.ToUInt32(vals, 0);
            res[1] = BitConverter.ToUInt32(vals, sizeof(uint));
            res[2] = BitConverter.ToUInt32(vals, sizeof(uint) * 2);
            res[3] = BitConverter.ToUInt32(vals, sizeof(uint) * 3);
            return res;
        }

        public static Guid GUID(uint value1, uint value2, uint value3, uint value4)
        {
            byte[] bytes = new byte[16];
            BitConverter.GetBytes(value1).CopyTo(bytes, 0);
            BitConverter.GetBytes(value2).CopyTo(bytes, sizeof(uint));
            BitConverter.GetBytes(value3).CopyTo(bytes, sizeof(uint) * 2);
            BitConverter.GetBytes(value4).CopyTo(bytes, sizeof(uint) * 3);
            return new Guid(bytes);
        }

        public static Guid ConvertToGUID(this string GuidString)
        {
            if (GuidString == null ||
            (GuidString[0] != '{') ||
            (GuidString[9] != '-') ||
            (GuidString[14] != '-') ||
            (GuidString[19] != '-') ||
            (GuidString[24] != '-') ||
            (GuidString[37] != '}'))
            {
                if (Guid.TryParse(GuidString, out Guid res1)) return res1;
                return Guid.Empty;
            }

            string byteText = GuidString.Substring(29, 8) + GuidString.Substring(20, 4) + GuidString.Substring(25, 4) + GuidString.Substring(10, 4) + GuidString.Substring(15, 4) + GuidString.Substring(1, 8);
            byte[] byteArr = ConvertHexStringToByteArray(byteText);
            Array.Reverse(byteArr);
            return new Guid(byteArr);
        }

        public static string ConvertToString(this Guid val)
        {
            byte[] byteArr = val.ToByteArray();
            Array.Reverse(byteArr);
            string bytes = BitConverter.ToString(byteArr).Replace("-", "");
            return ("{" + bytes.Substring(24, 8) + "-" + bytes.Substring(16, 4) + "-" + bytes.Substring(20, 4) + "-" + bytes.Substring(8, 4) + "-" + bytes.Substring(12, 4) + bytes.Substring(0, 8) + "}").ToUpperInvariant();
        }

        public static byte[] ConvertHexStringToByteArray(string hexString)
        {
            hexString = hexString.Replace(" ", string.Empty).Replace("-", string.Empty);

            byte[] data = new byte[hexString.Length / 2];
            for (int index = 0; index < data.Length; index++)
            {
                string byteValue = hexString.Substring(index * 2, 2);
                data[index] = byte.Parse(byteValue, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            }

            return data;
        }

        public static long AlignPadding(long pos, int align)
        {
            long remainder = pos % align;
            return pos + (remainder == 0 ? remainder : (align - remainder));
        }

        public static int AlignPadding(int pos, int align)
        {
            return (int)AlignPadding((long)pos, align);
        }

        public static int DivideAndRoundUp(int a, int b)
        {
            return (a + b - 1) / b;
        }

        public static bool IsNormal(this PropertySerializationContext context)
        {
            return context == PropertySerializationContext.Normal || context == PropertySerializationContext.CanBeZero;
        }

        public static string FixDirectorySeparatorsForDisk(this string path)
        {
            return path.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        }

        public static List<T> SortByDependencies<T>(this IEnumerable<T> allExports, IDictionary<T, IList<T>> dependencies)
        {
            var sortedSoFar = new List<T>();
            var visited = new HashSet<T>();

            foreach (var item in allExports) SortByDependenciesVisit(item, visited, sortedSoFar, dependencies);

            return sortedSoFar;
        }

        private static void SortByDependenciesVisit<T>(T item, HashSet<T> visited, List<T> sortedSoFar, IDictionary<T, IList<T>> dependencies)
        {
            if (!visited.Contains(item))
            {
                visited.Add(item);
                if (dependencies.ContainsKey(item))
                {
                    foreach (var dependency in dependencies[item]) SortByDependenciesVisit(dependency, visited, sortedSoFar, dependencies);
                }
                sortedSoFar.Add(item);
            }
            else
            {
                if (!sortedSoFar.Contains(item)) throw new FormatException("Cyclic dependency exists in preload dependency graph");
            }
        }
    }
}
