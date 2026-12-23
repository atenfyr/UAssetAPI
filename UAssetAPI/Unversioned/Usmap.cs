using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using UAssetAPI.CustomVersions;
using UAssetAPI.ExportTypes;
using UAssetAPI.FieldTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.UnrealTypes;

namespace UAssetAPI.Unversioned
{
    internal class UsmapSchemaPropertiesJsonConverter : Newtonsoft.Json.JsonConverter<IReadOnlyDictionary<int, UsmapProperty>>
    {
        public override IReadOnlyDictionary<int, UsmapProperty> ReadJson(JsonReader reader, Type objectType, IReadOnlyDictionary<int, UsmapProperty> existingValue, bool hasExistingValue, Newtonsoft.Json.JsonSerializer serializer)
        {
            return null;
        }

        public override void WriteJson(JsonWriter writer, IReadOnlyDictionary<int, UsmapProperty> value, Newtonsoft.Json.JsonSerializer serializer)
        {
            writer.WriteStartObject();
            foreach (KeyValuePair<int, UsmapProperty> entry in value)
            {
                if (entry.Value == null) continue;
                writer.WritePropertyName(entry.Value.Name);
                serializer.Serialize(writer, entry.Value.PropertyData?.ToString() ?? "null");
            }
            writer.WriteEndObject();
        }
    }


    public enum UsmapVersion : byte
    {
        /// <summary>
        /// Initial format.
        /// </summary>
        Initial,

        /// <summary>
        /// Adds optional asset package versioning
        /// </summary>
        PackageVersioning,

        /// <summary>
        /// 16-bit wide names in name map
        /// </summary>
        LongFName,

        /// <summary>
        /// 16-bit enum entry count
        /// </summary>
        LargeEnums,

        /// <summary>
        /// Adds enum values (instead of assuming ordinal)
        /// </summary>
        ExplicitEnumValues,

        /// <summary>
        /// Adds support for engine versioning information
        /// </summary>
        EngineVersioning,

        LatestPlusOne,
        Latest = LatestPlusOne - 1
    }

    public enum UsmapExtensionLayoutVersion : byte
    {
        /// <summary>
        /// Initial format.
        /// </summary>
        Initial
    }

    public enum UsmapStructKind : byte
    {
        None = 0,
        UScriptStruct = 1,
        UClass = 2,
    }

    public enum UsmapCompressionMethod : byte
    {
        None,
        Oodle,
        Brotli,
        ZStandard,

        Unknown = 0xFF
    };

    public enum UsmapPropertyType
    {
        ByteProperty,
        BoolProperty,
        IntProperty,
        FloatProperty,
        ObjectProperty,
        NameProperty,
        DelegateProperty,
        DoubleProperty,
        ArrayProperty,
        StructProperty,
        StrProperty,
        TextProperty,
        InterfaceProperty,
        MulticastDelegateProperty,
        WeakObjectProperty, //
        LazyObjectProperty, // When deserialized, these 3 properties will be SoftObjects
        AssetObjectProperty, //
        SoftObjectProperty,
        UInt64Property,
        UInt32Property,
        UInt16Property,
        Int64Property,
        Int16Property,
        Int8Property,
        MapProperty,
        SetProperty,
        EnumProperty,
        FieldPathProperty,
        OptionalProperty,
        Utf8StrProperty,
        AnsiStrProperty,

        ClassProperty,
        MulticastInlineDelegateProperty,
        SoftClassProperty,
        VerseStringProperty,
        VerseDynamicProperty,
        VerseFunctionProperty,

        CustomProperty_FD = 0xFD,
        CustomProperty_FE = 0xFE,
        Unknown = 0xFF
    };

    public class UsmapMapData : UsmapPropertyData
    {
        public UsmapPropertyData InnerType;
        public UsmapPropertyData ValueType;

        public UsmapMapData()
        {
            Type = UsmapPropertyType.MapProperty;
        }
        public override string ToString()
        {
            return base.ToString() + "<" + InnerType.ToString() + ", " + ValueType.ToString() + ">";
        }

    }

    public class UsmapArrayData : UsmapPropertyData
    {
        public UsmapPropertyData InnerType;

        public UsmapArrayData(UsmapPropertyType type) // array or map
        {
            Type = type;
        }

        public override string ToString()
        {
            return base.ToString() + "<" + InnerType.ToString() + ">";
        }
    }

    public class UsmapStructData : UsmapPropertyData
    {
        public string StructType;

        public UsmapStructData(string structType)
        {
            StructType = structType;
            Type = UsmapPropertyType.StructProperty;
        }

        public UsmapStructData()
        {
            Type = UsmapPropertyType.StructProperty;
        }

        public override string ToString()
        {
            return base.ToString() + "<" + StructType + ">";
        }
    }

    public class UsmapEnumData : UsmapPropertyData
    {
        public UsmapPropertyData InnerType;
        public string Name;
        public List<string> Values;

        public UsmapEnumData(string name, List<string> values)
        {
            Name = name;
            Values = values;
            Type = UsmapPropertyType.EnumProperty;
        }

        public UsmapEnumData()
        {
            Type = UsmapPropertyType.EnumProperty;
        }

        public override string ToString()
        {
            return base.ToString() + "<" + Name + "<" + InnerType.ToString() + ">>";
        }
    }

    public class UsmapPropertyData
    {
        public UsmapPropertyType Type = UsmapPropertyType.Unknown;

        public UsmapPropertyData(UsmapPropertyType type)
        {
            Type = type;
        }

        public UsmapPropertyData()
        {

        }

        public override string ToString()
        {
            return Type.ToString();
        }
    }

    public class UsmapProperty : ICloneable
    {
        public string Name;
        public int SchemaIndex;
        public int ArrayIndex; // not serialized
        public int ArraySize;
        [JsonConverter(typeof(StringEnumConverter))]
        public EPropertyFlags PropertyFlags;
        public UsmapPropertyData PropertyData;

        public UsmapProperty(string name, int schemaIndex, int arrayIndex, int arraySize, UsmapPropertyData propertyData)
        {
            Name = name;
            SchemaIndex = schemaIndex;
            ArrayIndex = arrayIndex;
            ArraySize = arraySize;
            PropertyData = propertyData;
        }

        public object Clone()
        {
            return new UsmapProperty(Name, SchemaIndex, ArrayIndex, ArraySize, PropertyData);
        }

        public override string ToString()
        {
            return Name + " : " + SchemaIndex + " : " + ArrayIndex + " : " + ArraySize + " : (" + PropertyData.ToString() + ")";
        }
    }

    internal class PropertyMapComparer : IEqualityComparer<Tuple<string, int>>
    {
        public StringComparer Comparer;

        public bool Equals(Tuple<string, int> lhs, Tuple<string, int> rhs)
        {
            return Comparer.Equals(lhs.Item1, rhs.Item1) && lhs.Item2 == rhs.Item2;
        }

        public int GetHashCode(Tuple<string, int> tuple)
        {
            return Comparer.GetHashCode(tuple.Item1) ^ tuple.Item2.GetHashCode();
        }
    }

    public class UsmapSchema
    {
        public Usmap Parent = null;
        public string Name
        {
            get { PopulateIfNeeded(); return _Name; }
            set { _Name = value; }
        }
        public string SuperType
        {
            get { PopulateIfNeeded(); return _SuperType; }
            set { _SuperType = value; }
        }
        public string SuperTypeModulePath
        {
            get { PopulateIfNeeded(); return _SuperTypeModulePath; }
            set { _SuperTypeModulePath = value; }
        }
        [JsonIgnore]
        public int PropCount
        {
            get { PopulateIfNeeded(); return _PropCount; }
            set { _PropCount = value; }
        }
        public string ModulePath
        {
            get { PopulateIfNeeded(); return _ModulePath; }
            set { _ModulePath = value; }
        }
        [JsonConverter(typeof(StringEnumConverter))]
        public UsmapStructKind StructKind
        {
            get { PopulateIfNeeded(); return _StructKind; }
            set { _StructKind = value; }
        }
        public int StructOrClassFlags
        {
            get { PopulateIfNeeded(); return _StructOrClassFlags; }
            set { _StructOrClassFlags = value; }
        }
        public Dictionary<string, object> DefaultValues
        {
            get { PopulateIfNeeded(); return _DefaultValues; }
            set { _DefaultValues = value; }
        }
        [JsonIgnore]
        public bool FromAsset = false;

        [JsonIgnore]
        private string _Name;
        [JsonIgnore]
        private string _SuperType;
        [JsonIgnore]
        private string _SuperTypeModulePath;
        [JsonIgnore]
        private int _PropCount;
        [JsonIgnore]
        private string _ModulePath;
        [JsonIgnore]
        private UsmapStructKind _StructKind;
        [JsonIgnore]
        private int _StructOrClassFlags;
        [JsonIgnore]
        private Dictionary<string, object> _DefaultValues;

        [JsonConverter(typeof(UsmapSchemaPropertiesJsonConverter))]
        public IReadOnlyDictionary<int, UsmapProperty> Properties { get { PopulateIfNeeded(); return propertiesInternal; } }

        [JsonIgnore]
        internal ConcurrentDictionary<int, UsmapProperty> propertiesInternal;
        [JsonIgnore]
        private ConcurrentDictionary<Tuple<string, int>, UsmapProperty> PropertiesMap { get { PopulateIfNeeded(); return _propertiesMap; } }

        private ConcurrentDictionary<Tuple<string, int>, UsmapProperty> _propertiesMap;

        [JsonIgnore]
        internal string JmapPath = null;
        [JsonIgnore]
        internal long JmapOffset = -1;
        [JsonIgnore]
        internal long JmapSize = -1;
        [JsonIgnore]
        internal bool IsPopulated = false;

        internal void PopulateIfNeeded()
        {
            if (!IsPopulated && JmapOffset >= 0 && JmapSize >= 0 && JmapPath != null)
            {
                using (FileStream fs = File.OpenRead(JmapPath))
                {
                    fs.Seek(JmapOffset, SeekOrigin.Begin);
                    byte[] buffer = new byte[JmapSize];
                    int bytesRead = fs.Read(buffer);
                    PopulateIfNeeded(buffer.AsSpan(0, bytesRead));
                }
            }
        }

        internal void PopulateIfNeeded(ReadOnlySpan<byte> jsonData)
        {
            if (IsPopulated) return;
            IsPopulated = true;
            JmapHelper.ReadSchema(jsonData, this);
        }

        internal void PopulateIfNeeded(string jsonData)
        {
            if (IsPopulated) return;
            IsPopulated = true;
            JmapHelper.ReadSchema(jsonData, this);
        }

        internal void PopulateIfNeeded(JmapObjectBase objectBase)
        {
            if (IsPopulated) return;
            IsPopulated = true;
            JmapHelper.ReadSchema(objectBase, this);
        }

        public UsmapProperty GetProperty(string key, int dupIndex)
        {
            var keyTuple = new Tuple<string, int>(key, dupIndex);
            return PropertiesMap.ContainsKey(keyTuple) ? PropertiesMap[keyTuple] : null;
        }

        public void ConstructPropertiesMap(bool isCaseInsensitive)
        {
            _propertiesMap = new ConcurrentDictionary<Tuple<string, int>, UsmapProperty>(new PropertyMapComparer { Comparer = isCaseInsensitive ? StringComparer.InvariantCultureIgnoreCase : StringComparer.InvariantCulture });
            foreach (KeyValuePair<int, UsmapProperty> entry in propertiesInternal)
            {
                _propertiesMap[new Tuple<string, int>(entry.Value.Name, entry.Value.ArrayIndex)] = entry.Value;
            }
        }

        public UsmapSchema(string name, string superType, int propCount, ConcurrentDictionary<int, UsmapProperty> props, bool isCaseInsensitive, string superTypeModulePath, Usmap parent, bool fromAsset = false)
        {
            Name = name;
            SuperType = superType;
            SuperTypeModulePath = superTypeModulePath;
            PropCount = propCount;
            propertiesInternal = props;
            FromAsset = fromAsset;
            Parent = parent;

            ConstructPropertiesMap(isCaseInsensitive);

            IsPopulated = true;
        }

        public UsmapSchema()
        {

        }
    }

    public class UsmapEnum
    {
        public Usmap Parent = null;
        public string Name
        {
            get { PopulateIfNeeded(); return _Name; }
            set { _Name = value; }
        }
        public string ModulePath
        {
            get { PopulateIfNeeded(); return _ModulePath; }
            set { _ModulePath = value; }
        }
        public int EnumFlags
        {
            get { PopulateIfNeeded(); return _EnumFlags; }
            set { _EnumFlags = value; }
        }
        public ConcurrentDictionary<long, string> Values
        {
            get { PopulateIfNeeded(); return _Values; }
            set { _Values = value; }
        }

        [JsonIgnore]
        private string _Name;
        [JsonIgnore]
        private string _ModulePath;
        [JsonIgnore]
        private int _EnumFlags;
        [JsonIgnore]
        internal ConcurrentDictionary<long, string> _Values;

        [JsonIgnore]
        internal string JmapPath = null;
        [JsonIgnore]
        internal long JmapOffset = -1;
        [JsonIgnore]
        internal long JmapSize = -1;
        [JsonIgnore]
        internal bool IsPopulated = false;

        internal void PopulateIfNeeded()
        {
            if (!IsPopulated && JmapOffset >= 0 && JmapSize >= 0 && JmapPath != null)
            {
                using (FileStream fs = File.OpenRead(JmapPath))
                {
                    fs.Seek(JmapOffset, SeekOrigin.Begin);
                    byte[] buffer = new byte[JmapSize];
                    int bytesRead = fs.Read(buffer);
                    PopulateIfNeeded(buffer.AsSpan(0, bytesRead));
                }
            }
        }

        internal void PopulateIfNeeded(ReadOnlySpan<byte> jsonData)
        {
            if (IsPopulated) return;
            IsPopulated = true;
            JmapHelper.ReadEnum(jsonData, this);
        }

        internal void PopulateIfNeeded(string jsonData)
        {
            if (IsPopulated) return;
            IsPopulated = true;
            JmapHelper.ReadEnum(jsonData, this);
        }

        internal void PopulateIfNeeded(JmapObjectBase objectBase)
        {
            if (IsPopulated) return;
            IsPopulated = true;
            JmapHelper.ReadEnum(objectBase, this);
        }

        public UsmapEnum(string name, ConcurrentDictionary<long, string> values, Usmap parent)
        {
            Name = name;
            Values = values;
            Parent = parent;
            IsPopulated = true;
        }

        public UsmapEnum()
        {

        }
    }


    public class Usmap
    {
        /// <summary>
        /// The path of the file on disk. This does not need to be specified for regular parsing.
        /// </summary>
        [JsonIgnore]
        public string FilePath;

        /// <summary>
        /// Magic number for the .usmap format
        /// </summary>
        [JsonIgnore]
        internal static readonly ushort USMAP_MAGIC = 0x30C4;

        /// <summary>
        /// .usmap file version
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public UsmapVersion Version;

        /// <summary>
        /// Game engine version (usmap v5)
        /// </summary>
        public FEngineVersion GameEngineVersion;

        /// <summary>
        /// Game UE4 object version
        /// </summary>
        public ObjectVersion FileVersionUE4;

        /// <summary>
        /// Game UE5 object version
        /// </summary>
        public ObjectVersionUE5 FileVersionUE5;

        /// <summary>
        /// All the custom versions stored in the archive.
        /// </summary>
        public List<CustomVersion> CustomVersionContainer = null;

        public uint NetCL;

        private bool _AreFNamesCaseInsensitive = true;
        /// <summary>
        /// Whether or not FNames are case insensitive. Modifying this property is an expensive operation, and will re-construct several dictionaries.
        /// </summary>
        public bool AreFNamesCaseInsensitive
        {
            get
            {
                return _AreFNamesCaseInsensitive;
            }
            set
            {
                if (value == _AreFNamesCaseInsensitive) return;
                _AreFNamesCaseInsensitive = value;

                var EnumMapNuevo = new Dictionary<string, UsmapEnum>(value ? StringComparer.InvariantCultureIgnoreCase : StringComparer.InvariantCulture);
                foreach (var entry in EnumMap) EnumMapNuevo.Add(entry.Key, entry.Value);
                EnumMap = EnumMapNuevo;

                var SchemasNuevo = new Dictionary<string, UsmapSchema>(value ? StringComparer.InvariantCultureIgnoreCase : StringComparer.InvariantCulture);
                foreach (var entry in Schemas)
                {
                    entry.Value.ConstructPropertiesMap(value);
                    SchemasNuevo.Add(entry.Key, entry.Value);
                }
                Schemas = SchemasNuevo;
            }
        }

        /// <summary>
        /// Whether or not to skip blueprint schemas serialized in this mappings file.
        /// </summary>
        [JsonIgnore]
        public bool SkipBlueprintSchemas = false;

        /// <summary>
        /// .usmap name map
        /// </summary>
        [JsonIgnore]
        public List<string> NameMap;

        /// <summary>
        /// .usmap enum map
        /// </summary>
        public IDictionary<string, UsmapEnum> EnumMap;

        /// <summary>
        /// .usmap schema map
        /// </summary>
        public IDictionary<string, UsmapSchema> Schemas;

        /// <summary>
        /// List of extensions that failed to parse.
        /// </summary>
        public List<string> FailedExtensions;

        /// <summary>
        /// Serialize this usmap as JSON. This should only be used for debugging or visualization.
        /// <para/>
        /// The serialized JSON is lossy and cannot be converted back into a complete .usmap file.
        /// </summary>
        /// <returns>The serialized JSON as a string.</returns>
        public string SerializeJSON(Formatting jsonFormatting = Formatting.None)
        {
            return JsonConvert.SerializeObject(this, jsonFormatting);
        }

        private static UsmapPropertyData ConvertFPropertyToUsmapPropertyData(StructExport exp, FProperty entry)
        {
            var typ = entry.GetUsmapPropertyType();
            UsmapPropertyData converted1;
            switch (typ)
            {
                case UsmapPropertyType.EnumProperty:
                    {
                        FPackageIndex enumIndex = (entry as FEnumProperty).Enum;
                        var underlyingProp = (entry as FEnumProperty).UnderlyingProp;
                        if (enumIndex.IsExport())
                        {
                            var exp2 = enumIndex.ToExport<EnumExport>(exp.Asset);
                            var allNames = new List<string>();
                            foreach (var cosa in exp2.Enum.Names) allNames.Add(cosa.Item1.ToString());
                            converted1 = new UsmapEnumData(exp2.ObjectName.ToString(), allNames) { InnerType = ConvertFPropertyToUsmapPropertyData(exp, underlyingProp) };
                        }
                        else if (enumIndex.IsImport())
                        {
                            string enumName = enumIndex.ToImport(exp.Asset).ObjectName?.Value.Value;
                            if (string.IsNullOrEmpty(enumName) || !exp.Asset.Mappings.EnumMap.TryGetValue(enumName, out UsmapEnum value))
                            {
                                if (!exp.Asset.HasUnversionedProperties)
                                {
                                    return new UsmapEnumData(enumName, []) { InnerType = new UsmapPropertyData(UsmapPropertyType.ByteProperty) };
                                }
                                else
                                {
                                    throw new InvalidOperationException("Attempt to index into non-existent enum " + enumName);
                                }
                            }
                            var allNames = new List<string>();
                            foreach (var cosa in value.Values) allNames.Add(cosa.ToString());
                            converted1 = new UsmapEnumData(enumName, allNames) { InnerType = ConvertFPropertyToUsmapPropertyData(exp, underlyingProp) };
                        }
                        else
                        {
                            converted1 = null;
                        }
                    }
                    break;
                case UsmapPropertyType.ByteProperty:
                    {
                        FPackageIndex enumIndex = (entry as FByteProperty).Enum;
                        if (enumIndex.IsExport())
                        {
                            var exp2 = enumIndex.ToExport<EnumExport>(exp.Asset);
                            var allNames = new List<string>();
                            foreach (var cosa in exp2.Enum.Names) allNames.Add(cosa.Item1.ToString());
                            converted1 = new UsmapEnumData(exp2.ObjectName.ToString(), allNames) { InnerType = new UsmapPropertyData(UsmapPropertyType.ByteProperty) };
                        }
                        else if (enumIndex.IsImport())
                        {
                            string enumName = enumIndex.ToImport(exp.Asset).ObjectName?.Value.Value;
                            if (string.IsNullOrEmpty(enumName) || !exp.Asset.Mappings.EnumMap.TryGetValue(enumName, out UsmapEnum value))
                            {
                                if (!exp.Asset.HasUnversionedProperties)
                                {
                                    return new UsmapEnumData(enumName, []) { InnerType = new UsmapPropertyData(UsmapPropertyType.ByteProperty) };
                                }
                                else
                                {
                                    throw new InvalidOperationException("Attempt to index into non-existent enum " + enumName);
                                }
                            }
                            var allNames = new List<string>();
                            foreach (var cosa in value.Values) allNames.Add(cosa.ToString());
                            converted1 = new UsmapEnumData(enumName, allNames) { InnerType = new UsmapPropertyData(UsmapPropertyType.ByteProperty) };
                        }
                        else
                        {
                            converted1 = new UsmapPropertyData(UsmapPropertyType.ByteProperty); // this is most likely an InnerType of an EnumProperty
                        }
                    }
                    break;
                case UsmapPropertyType.StructProperty:
                    var strucstr = Export.GetClassTypeForAncestry((entry as FStructProperty).Struct, exp.Asset, out _);
                    converted1 = new UsmapStructData(strucstr.ToString());
                    break;
                case UsmapPropertyType.SetProperty:
                    converted1 = new UsmapArrayData(typ) { InnerType = ConvertFPropertyToUsmapPropertyData(exp, (entry as FSetProperty).ElementProp) };
                    break;
                case UsmapPropertyType.ArrayProperty:
                    converted1 = new UsmapArrayData(typ) { InnerType = ConvertFPropertyToUsmapPropertyData(exp, (entry as FArrayProperty).Inner) };
                    break;
                case UsmapPropertyType.MapProperty:
                    converted1 = new UsmapMapData()
                    {
                        InnerType = ConvertFPropertyToUsmapPropertyData(exp, (entry as FMapProperty).KeyProp),
                        ValueType = ConvertFPropertyToUsmapPropertyData(exp, (entry as FMapProperty).ValueProp)
                    };
                    break;
                default:
                    converted1 = new UsmapPropertyData(typ);
                    break;
            }
            return converted1;
        }

        private static UsmapPropertyData ConvertUPropertyToUsmapPropertyData(PropertyExport exp)
        {
            var asset = exp.Asset;
            var typ = exp.Property.GetUsmapPropertyType();
            UsmapPropertyData converted;
            switch (exp.Property)
            {
                case UEnumProperty enumprop:
                    var enumIndex = enumprop.Enum;
                    var underlyingProp = enumprop.UnderlyingProp;
                    if (enumIndex.IsExport())
                    {
                        var exp2 = enumIndex.ToExport<EnumExport>(exp.Asset);
                        var allNames = new List<string>();
                        foreach (var cosa in exp2.Enum.Names) allNames.Add(cosa.Item1.ToString());
                        converted = new UsmapEnumData(exp2.ObjectName.ToString(), allNames) { InnerType = ConvertUPropertyToUsmapPropertyData(underlyingProp.ToExport<PropertyExport>(asset)) };
                    }
                    else if (enumIndex.IsImport())
                    {
                        string enumName = enumIndex.ToImport(exp.Asset).ObjectName?.Value.Value;
                        if (enumName == null || !exp.Asset.Mappings.EnumMap.TryGetValue(enumName, out UsmapEnum value))
                        {
                            if (!exp.Asset.HasUnversionedProperties)
                            {
                                return new UsmapEnumData(enumName, []) { InnerType = new UsmapPropertyData(UsmapPropertyType.ByteProperty) };
                            }
                            else
                            {
                                throw new InvalidOperationException("Attempt to index into non-existent enum " + enumName);
                            }
                        }
                        var allNames = new List<string>();
                        foreach (var cosa in value.Values) allNames.Add(cosa.ToString());
                        converted = new UsmapEnumData(enumName, allNames) { InnerType = ConvertUPropertyToUsmapPropertyData(underlyingProp.ToExport<PropertyExport>(asset)) };
                    }
                    else
                    {
                        converted = null;
                    }
                    break;
                case UByteProperty byt:
                    enumIndex = byt.Enum;
                    if (enumIndex.IsExport())
                    {
                        var exp2 = enumIndex.ToExport<EnumExport>(exp.Asset);
                        var allNames = new List<string>();
                        foreach (var cosa in exp2.Enum.Names) allNames.Add(cosa.Item1.ToString());
                        converted = new UsmapEnumData(exp2.ObjectName.ToString(), allNames) { InnerType = new UsmapPropertyData(UsmapPropertyType.ByteProperty) };
                    }
                    else if (enumIndex.IsImport())
                    {
                        string enumName = enumIndex.ToImport(exp.Asset).ObjectName?.Value.Value;
                        if (enumName == null || !exp.Asset.Mappings.EnumMap.TryGetValue(enumName, out UsmapEnum value))
                        {
                            if (!exp.Asset.HasUnversionedProperties)
                            {
                                return new UsmapEnumData(enumName, []) { InnerType = new UsmapPropertyData(UsmapPropertyType.ByteProperty) };
                            }
                            else
                            {
                                //should not happen cause it was before 425 
                                throw new InvalidOperationException("Attempt to index into non-existent enum " + enumName);
                            }
                        }
                        var allNames = new List<string>();
                        foreach (var cosa in value.Values) allNames.Add(cosa.ToString());
                        converted = new UsmapEnumData(enumName, allNames) { InnerType = new UsmapPropertyData(UsmapPropertyType.ByteProperty) };
                    }
                    else
                    {
                        converted = new UsmapPropertyData(UsmapPropertyType.ByteProperty); // this is most likely an InnerType of an EnumProperty
                    }
                    break;
                case UStructProperty strukt:
                    var strucstr = Export.GetClassTypeForAncestry(strukt.Struct, asset, out _);
                    converted = new UsmapStructData(strucstr.ToString());
                    break;
                case UArrayProperty array:
                    converted = new UsmapArrayData(UsmapPropertyType.ArrayProperty) { InnerType = ConvertUPropertyToUsmapPropertyData(array.Inner.ToExport<PropertyExport>(asset)) };
                    break;
                case USetProperty set:
                    converted = new UsmapArrayData(UsmapPropertyType.SetProperty) { InnerType = ConvertUPropertyToUsmapPropertyData(set.ElementProp.ToExport<PropertyExport>(asset)) };
                    break;
                case UMapProperty map:
                    converted = new UsmapMapData()
                    {
                        InnerType = ConvertUPropertyToUsmapPropertyData(map.KeyProp.ToExport<PropertyExport>(asset)),
                        ValueType = ConvertUPropertyToUsmapPropertyData(map.ValueProp.ToExport<PropertyExport>(asset))
                    };
                    break;
                default:
                    converted = new UsmapPropertyData(typ);
                    break;
            }
            return converted;
        }

        public static UsmapSchema GetSchemaFromStructExport(string exportName, UAsset asset)
        {
            if (asset == null) throw new InvalidOperationException("Cannot evaluate struct export without package reference");
            foreach (var exp in asset.Exports)
            {
                if (exp.ObjectName.Value.Value == exportName && exp is StructExport sexp) return GetSchemaFromStructExport(sexp, asset.Mappings, asset.Mappings?.AreFNamesCaseInsensitive ?? true);
            }
            return null;
        }

        public static UsmapSchema GetSchemaFromStructExport(StructExport exp, Usmap parent, bool isCaseInsensitive)
        {
            var res = new ConcurrentDictionary<int, UsmapProperty>();
            int idx = 0;
            if (exp.Asset.GetCustomVersion<FCoreObjectVersion>() >= FCoreObjectVersion.FProperties)
            {
                foreach (FProperty entry in exp.LoadedProperties)
                {
                    UsmapProperty converted = new UsmapProperty(entry.Name.ToString(), idx, 0, 1, ConvertFPropertyToUsmapPropertyData(exp, entry));
                    res[idx] = converted;
                    idx++;
                }
            }
            else
            {
                List<FPackageIndex> childlist = [];
                if (exp.Asset.GetCustomVersion<FFrameworkObjectVersion>() < FFrameworkObjectVersion.RemoveUField_Next && exp.Children.Length > 0)
                {
                    var next = exp.Children.First();
                    while (!next.IsNull())
                    {
                        childlist.Add(next);
                        next = next.ToExport(exp.Asset) switch
                        {
                            FunctionExport func => func.Field?.Next,
                            PropertyExport prop => prop.Property?.Next,
                            _ => null
                        };
                    }
                }
                var children = exp.Asset.GetCustomVersion<FFrameworkObjectVersion>() >= FFrameworkObjectVersion.RemoveUField_Next ? exp.Children : childlist.ToArray();

                foreach (var entry in children)
                {
                    if (entry.ToExport(exp.Asset) is not PropertyExport field) continue;

                    UsmapProperty converted = new UsmapProperty(field.ObjectName.ToString(), idx, 0, 1, ConvertUPropertyToUsmapPropertyData(field));
                    res[idx] = converted;
                    idx++;
                }
            }

            string ssName = exp.SuperStruct.IsImport() ? exp.SuperStruct.ToImport(exp.Asset).ObjectName.ToString() : null;
            string ssPath = (exp.SuperStruct.IsImport() && exp.SuperStruct.ToImport(exp.Asset).OuterIndex.IsImport()) ? exp.SuperStruct.ToImport(exp.Asset).OuterIndex.ToImport(exp.Asset).ObjectName.ToString() : null;
            return new UsmapSchema(exp.ObjectName.ToString(), ssName, res.Count, res, isCaseInsensitive, ssPath, parent, true);
        }

        /// <summary>
        /// Get all ancestor names of a schema.
        /// </summary>
        /// <param name="schemaName">The name of the schema of interest.</param>
        /// <param name="modulePath">Module path of the schema of interest.</param>
        /// <param name="asset">An asset to also search for schemas within.</param>
        /// <returns>A list of the schema's ancestors (including the schema itself).</returns>
        public IList<string> GetAllSchemaAncestors(string schemaName, string modulePath = null, UAsset asset = null)
        {
            List<string> res = new List<string>();
            UsmapSchema relevantSchema = this.GetSchemaFromName(schemaName, asset, modulePath, false);
            while (schemaName != null && relevantSchema != null)
            {
                res.Add(relevantSchema.Name);
                schemaName = relevantSchema.SuperType;
                relevantSchema = this.GetSchemaFromName(schemaName, asset, relevantSchema.SuperTypeModulePath, false);
            }
            return res;
        }

        /// <summary>
        /// Retrieve all the properties that a particular schema can reference.
        /// </summary>
        /// <param name="schemaName">The name of the schema of interest.</param>
        /// <param name="modulePath">Module path of the schema of interest.</param>
        /// <param name="asset">An asset to also search for schemas within.</param>
        /// <returns>All the properties that the schema can reference.</returns>
        public IList<UsmapProperty> GetAllProperties(string schemaName, string modulePath = null, UAsset asset = null)
        {
            List<UsmapProperty> res = new List<UsmapProperty>();
            UsmapSchema relevantSchema = this.GetSchemaFromName(schemaName, asset, modulePath);
            while (schemaName != null && relevantSchema != null)
            {
                res.AddRange(relevantSchema.Properties.Values);
                relevantSchema = this.GetSchemaFromName(relevantSchema.SuperType, asset, relevantSchema.SuperTypeModulePath, false);
            }
            return res;
        }

        /// <summary>
        /// Retrieve all the properties that a particular schema can reference as an annotated, human-readable text file.
        /// </summary>
        /// <param name="schemaName">The name of the schema of interest.</param>
        /// <param name="asset">An asset to also search for schemas within.</param>
        /// <param name="customAnnotations">A map of strings to give custom annotations.</param>
        /// <param name="recursive">Whether or not to dump data for parent schemas as well.</param>
        /// <param name="headerPrefix">The prefix of the subheader for each relevant schema.</param>
        /// <param name="headerSuffix">The suffix of the subheader for each relevant schema.</param>
        /// <returns>An annotated, human-readable text file containing the properties that the schema can reference.</returns>
        public string GetAllPropertiesAnnotated(string schemaName, UAsset asset, IDictionary<string, string> customAnnotations = null, bool recursive = true, string headerPrefix = "--- ", string headerSuffix = " ---")
        {
            string tab = "    ";
            List<string> res = new List<string>();
            bool hasDoneFirst = false;
            UsmapSchema relevantSchema = this.GetSchemaFromName(schemaName, asset);
            while (schemaName != null && relevantSchema != null)
            {
                string schemaAnnotation = relevantSchema.FromAsset ? " (blueprint)" : string.Empty;
                res.Add(headerPrefix + schemaName + schemaAnnotation + headerSuffix);

                if (recursive || !hasDoneFirst)
                {
                    foreach (UsmapProperty prop in relevantSchema.Properties.Values)
                    {
                        if (prop.ArrayIndex > 0) continue;
                        string propAnnotation = customAnnotations != null && customAnnotations.ContainsKey(prop.Name) ? (" (" + customAnnotations[prop.Name] + ")") : string.Empty;
                        res.Add(prop.Name + propAnnotation);
                        res.Add(tab + "Type: " + (prop.PropertyData?.Type.ToString() ?? "Unknown"));
                        if (relevantSchema?.DefaultValues != null && relevantSchema.DefaultValues.ContainsKey(prop.Name))
                        {
                            object defValue = relevantSchema.DefaultValues[prop.Name];
                            string defValueSerialized = System.Text.Json.JsonSerializer.Serialize(defValue, new JsonSerializerOptions { WriteIndented = true, IndentCharacter = tab[0], IndentSize = tab.Length }).Trim();
                            if (defValueSerialized.Contains('\n'))
                            {
                                defValueSerialized = "\n" + tab + tab + defValueSerialized.Replace("\n", "\n" + tab + tab);
                            }
                            res.Add(tab + "Default: " + defValueSerialized);
                        }
                        res.Add(string.Empty);
                    }
                    if (relevantSchema.Properties.Values.Count() == 0) res.Add("N/A");
                    res.Add(string.Empty);
                }

                schemaName = relevantSchema.SuperType;
                relevantSchema = this.GetSchemaFromName(schemaName, asset);
                hasDoneFirst = true;
            }
            return string.Join("\n", res.ToArray());
        }

        // not a set to ensure thread safety
        public ConcurrentDictionary<string, byte> PathsAlreadyProcessedForSchemas = new ConcurrentDictionary<string, byte>();
        public UsmapSchema GetSchemaFromName(string nm, UAsset asset = null, string modulePath = null, bool throwExceptions = true)
        {
            if (string.IsNullOrEmpty(nm)) return null;

            string withModulePath = null;
            if (modulePath != null) withModulePath = modulePath + "." + nm;

            string[] withoutModulePathComponents = nm.Split(".");
            string withoutModulePath = withoutModulePathComponents.Length > 1 ? withoutModulePathComponents[withoutModulePathComponents.Length - 1] : null;

            UsmapSchema relevantSchema = null;
            if (withModulePath != null && this.Schemas.ContainsKey(withModulePath))
            {
                relevantSchema = this.Schemas[withModulePath];
            }
            else if (this.Schemas.ContainsKey(nm)) // fallback to without module path
            {
                relevantSchema = this.Schemas[nm];
            }
            else if (withoutModulePath != null && this.Schemas.ContainsKey(withoutModulePath))
            {
                relevantSchema = this.Schemas[withoutModulePath];
            }
            else
            {
                // note: this is probably not needed anymore since we now collate schemas on asset load
                relevantSchema = Usmap.GetSchemaFromStructExport(nm, asset);
            }
            if (throwExceptions && relevantSchema == null) throw new FormatException("Failed to find a valid schema for parent name " + nm);
            return relevantSchema;
        }

        /// <summary>
        /// Attempts to retrieve the corresponding .usmap property, given its ancestry.
        /// </summary>
        /// <typeparam name="T">The type of property to output.</typeparam>
        /// <param name="propertyName">The name of the property to search for.</param>
        /// <param name="ancestry">The ancestry of the property to search for.</param>
        /// <param name="dupIndex">The duplication index of the property to search for. If unknown, set to 0.</param>
        /// <param name="asset">An asset to also search for schemas within.</param>
        /// <param name="propDat">The property.</param>
        /// <param name="idx">The index of the property.</param>
        /// <returns>Whether or not the property was successfully found.</returns>
        public bool TryGetProperty<T>(FName propertyName, AncestryInfo ancestry, int dupIndex, UAsset asset, out T propDat, out int idx) where T : UsmapProperty
        {
            propDat = null;

            idx = 0;
            var schemaName = ancestry.Parent.ToString();
            UsmapSchema relevantSchema = this.GetSchemaFromName(schemaName, asset);
            while (schemaName != null && relevantSchema != null)
            {
                propDat = relevantSchema.GetProperty(propertyName.ToString(), dupIndex) as T;
                if (propDat != null)
                {
                    idx += propDat.SchemaIndex;
                    return true;
                }

                idx += relevantSchema.PropCount;
                schemaName = relevantSchema.SuperType;
                relevantSchema = this.GetSchemaFromName(schemaName, asset);
            }

            return false;
        }

        /// <summary>
        /// Attempts to retrieve the corresponding .usmap property data corresponding to a specific property, given its ancestry.
        /// </summary>
        /// <typeparam name="T">The type of property data to output.</typeparam>
        /// <param name="propertyName">The name of the property to search for.</param>
        /// <param name="ancestry">The ancestry of the property to search for.</param>
        /// <param name="asset">An asset to also search for schemas within.</param>
        /// <param name="propDat">The property data.</param>
        /// <returns>Whether or not the property data was successfully found.</returns>
        public bool TryGetPropertyData<T>(FName propertyName, AncestryInfo ancestry, UAsset asset, out T propDat) where T : UsmapPropertyData
        {
            propDat = null;

            if (propertyName == null) return false;

            if (propertyName.IsDummy && int.TryParse(propertyName.Value.Value, out _))
            {
                // this is actually an array member; try to find its parent array
                if (this.TryGetPropertyData(ancestry.Parent, ancestry.CloneWithoutParent(), asset, out UsmapArrayData arrDat))
                {
                    propDat = arrDat.InnerType as T;
                    if (propDat != null) return true;
                }
            }

            var schemaName = ancestry.Parent?.Value?.Value;
            UsmapSchema relevantSchema = this.GetSchemaFromName(schemaName, asset, null, false);
            while (schemaName != null && relevantSchema != null)
            {
                propDat = relevantSchema.GetProperty(propertyName.Value.Value, 0)?.PropertyData as T;
                if (propDat != null) return true;
                schemaName = relevantSchema.SuperType;
                relevantSchema = this.GetSchemaFromName(schemaName, asset, null, false);
            }

            return false;
        }

        /// <summary>
        /// Creates a MemoryStream from an asset path.
        /// </summary>
        /// <param name="p">The path to the input file.</param>
        /// <returns>A new MemoryStream that stores the binary data of the input file.</returns>
        public static MemoryStream PathToStream(string p)
        {
            using (FileStream origStream = File.Open(p, FileMode.Open, FileAccess.Read))
            {
                MemoryStream completeStream = new MemoryStream();
                origStream.CopyTo(completeStream);

                completeStream.Seek(0, SeekOrigin.Begin);
                return completeStream;
            }
        }

        /// <summary>
        /// Creates a BinaryReader from an asset path.
        /// </summary>
        /// <param name="p">The path to the input file.</param>
        /// <returns>A new BinaryReader that stores the binary data of the input file.</returns>
        public UsmapBinaryReader PathToReader(string p)
        {
            return new UsmapBinaryReader(PathToStream(p), this);
        }

        public UsmapBinaryReader ReadHeader(UsmapBinaryReader reader)
        {
            reader.BaseStream.Seek(0, SeekOrigin.Begin);
            ushort fileSignature = reader.ReadUInt16();
            if (fileSignature != USMAP_MAGIC) throw new FormatException(".usmap: File signature mismatch");

            Version = (UsmapVersion)reader.ReadByte();
            if (Version < UsmapVersion.Initial || Version > UsmapVersion.Latest) throw new FormatException(".usmap: Unknown file version " + Version);

            // package versioning
            if (Version >= UsmapVersion.PackageVersioning)
            {
                bool bHasVersioning = reader.ReadInt32() > 0;
                if (bHasVersioning)
                {
                    if (Version >= UsmapVersion.EngineVersioning)
                    {
                        GameEngineVersion = new FEngineVersion(reader);
                    }

                    FileVersionUE4 = (ObjectVersion)reader.ReadInt32();
                    FileVersionUE5 = (ObjectVersionUE5)reader.ReadInt32();

                    CustomVersionContainer = new List<CustomVersion>();
                    int numCustomVersions = reader.ReadInt32();
                    for (int i = 0; i < numCustomVersions; i++)
                    {
                        var customVersionID = new Guid(reader.ReadBytes(16));
                        var customVersionNumber = reader.ReadInt32();
                        CustomVersionContainer.Add(new CustomVersion(customVersionID, customVersionNumber));
                    }

                    NetCL = reader.ReadUInt32();
                }
            }

            UsmapCompressionMethod compressionMethod = (UsmapCompressionMethod)reader.ReadByte();

            uint compressedSize = reader.ReadUInt32();
            uint decompressedSize = reader.ReadUInt32();

            switch (compressionMethod)
            {
                case UsmapCompressionMethod.None:
                    if (compressedSize != decompressedSize) throw new FormatException(".usmap: Compressed size must be equal to decompressed size");
                    return reader;
                case UsmapCompressionMethod.ZStandard:
                    {
                        byte[] dat = new ZstdSharp.Decompressor().Unwrap(reader.ReadBytes((int)compressedSize), (int)decompressedSize).ToArray();
                        return new UsmapBinaryReader(new MemoryStream(dat), this);
                    }
                default:
                    throw new NotImplementedException(".usmap: Compression method " + compressionMethod + " is unimplemented");
            }
        }

        internal static UsmapPropertyData InitPropData(UsmapPropertyType type)
        {
            return type switch
            {
                UsmapPropertyType.EnumProperty => new UsmapEnumData(),
                UsmapPropertyType.StructProperty => new UsmapStructData(),
                UsmapPropertyType.SetProperty or UsmapPropertyType.ArrayProperty or UsmapPropertyType.OptionalProperty => new UsmapArrayData(type),
                UsmapPropertyType.MapProperty => new UsmapMapData(),
                _ => new UsmapPropertyData(type),
            };
        }

        private UsmapPropertyData DeserializePropData(UsmapBinaryReader reader)
        {
            var res = InitPropData((UsmapPropertyType)reader.ReadByte());
            switch (res.Type)
            {
                case UsmapPropertyType.EnumProperty:
                    ((UsmapEnumData)res).InnerType = DeserializePropData(reader);
                    ((UsmapEnumData)res).Name = reader.ReadName();
                    break;
                case UsmapPropertyType.StructProperty:
                    ((UsmapStructData)res).StructType = reader.ReadName();
                    break;
                case UsmapPropertyType.SetProperty:
                case UsmapPropertyType.ArrayProperty:
                case UsmapPropertyType.OptionalProperty:
                    ((UsmapArrayData)res).InnerType = DeserializePropData(reader);
                    break;
                case UsmapPropertyType.MapProperty:
                    ((UsmapMapData)res).InnerType = DeserializePropData(reader);
                    ((UsmapMapData)res).ValueType = DeserializePropData(reader);
                    break;
                default:
                    break;
            }
            return res;
        }

        public void ReadUSMAP(UsmapBinaryReader compressedReader)
        {
            var reader = ReadHeader(compressedReader);

            // part 1: names
            //Console.WriteLine(reader.BaseStream.Position);
            NameMap = new List<string>();
            int numNames = reader.ReadInt32();
            for (int i = 0; i < numNames; i++)
            {
                int fixedLength = Version >= UsmapVersion.LongFName ? (int)reader.ReadInt16() : (int)reader.ReadByte();
                var str = reader.ReadString(fixedLength);
                NameMap.Add(str);
            }

            // part 2: enums
            //Console.WriteLine(reader.BaseStream.Position);
            EnumMap = new ConcurrentDictionary<string, UsmapEnum>(AreFNamesCaseInsensitive ? StringComparer.InvariantCultureIgnoreCase : StringComparer.InvariantCulture);
            int numEnums = reader.ReadInt32();
            UsmapEnum[] enumIndexMap = new UsmapEnum[numEnums];
            for (int i = 0; i < numEnums; i++)
            {
                string enumName = reader.ReadName();

                var newEnum = new UsmapEnum(enumName, new ConcurrentDictionary<long, string>(), this);
                int numEnumEntries = Version >= UsmapVersion.LargeEnums ? (int)reader.ReadInt16() : (int)reader.ReadByte();

                if (Version >= UsmapVersion.ExplicitEnumValues)
                {
                    for (int j = 0; j < numEnumEntries; j++)
                    {
                        var value = reader.ReadInt64();
                        var name = reader.ReadName();
                        newEnum.Values[value] = name;
                    }
                }
                else
                {
                    for (int j = 0; j < numEnumEntries; j++)
                    {
                        newEnum.Values[j] = reader.ReadName();
                    }
                }

                enumIndexMap[i] = newEnum;
                if (!EnumMap.ContainsKey(enumName))
                {
                    EnumMap[enumName] = newEnum;
                }
            }

            // part 3: schema
            //Console.WriteLine(reader.BaseStream.Position);
            Schemas = new ConcurrentDictionary<string, UsmapSchema>(AreFNamesCaseInsensitive ? StringComparer.InvariantCultureIgnoreCase : StringComparer.InvariantCulture);
            int numSchema = reader.ReadInt32();
            UsmapSchema[] schemaIndexMap = new UsmapSchema[numSchema];
            for (int i = 0; i < numSchema; i++)
            {
                string schemaName = reader.ReadName();
                string schemaSuperName = reader.ReadName();
                ushort numProps = reader.ReadUInt16();
                ushort serializablePropCount = reader.ReadUInt16();
                ConcurrentDictionary<int, UsmapProperty> props = new ConcurrentDictionary<int, UsmapProperty>();
                for (int j = 0; j < serializablePropCount; j++)
                {
                    ushort SchemaIdx = reader.ReadUInt16();
                    byte ArraySize = reader.ReadByte();
                    string Name = reader.ReadName();

                    var currProp = new UsmapProperty(Name, SchemaIdx, 0, ArraySize, null);
                    currProp.PropertyData = DeserializePropData(reader);
                    for (int k = 0; k < ArraySize; k++)
                    {
                        var cln = (UsmapProperty)currProp.Clone();
                        cln.SchemaIndex = (ushort)(SchemaIdx + k);
                        cln.ArrayIndex = (ushort)k;
                        props[SchemaIdx + k] = cln;
                    }
                }

                var newSchema = new UsmapSchema(schemaName, schemaSuperName, numProps, props, this.AreFNamesCaseInsensitive, null, this);
                schemaIndexMap[i] = newSchema;

                if (SkipBlueprintSchemas && schemaName.Length >= 2 && schemaName.EndsWith("_C")) continue;
                if (SkipBlueprintSchemas && schemaName == "AnimBlueprintGeneratedConstantData") continue;
                if (SkipBlueprintSchemas && schemaName == "AnimBlueprintGeneratedMutableData") continue;

                // add to schema map
                Schemas[schemaName] = newSchema;
            }

            void ReadExtension(string extId, uint extLeng)
            {
                long endPos = reader.BaseStream.Position + extLeng;

                switch (extId)
                {
                    case "PPTH": // Replaces MODL, reuses name map and added full names for Enums
                        byte ppthVer = reader.ReadByte();
                        if (ppthVer > 0) break;

                        int ppthNumEnums = reader.ReadInt32();
                        for (int i = 0; i < ppthNumEnums; i++)
                        {
                            enumIndexMap[i].ModulePath = reader.ReadName();
                        }
                        int ppthNumSchemas = reader.ReadInt32();
                        for (int i = 0; i < ppthNumSchemas; i++)
                        {
                            schemaIndexMap[i].ModulePath = reader.ReadName();
                            Schemas[schemaIndexMap[i].ModulePath + "." + schemaIndexMap[i].Name] = schemaIndexMap[i];
                        }

                        if (reader.BaseStream.Position != endPos) throw new FormatException("Failed to parse extension " + extId + ": ended at " + reader.BaseStream.Position + ", expected " + endPos);
                        break;
                    case "EATR": // Extended Attributes
                        byte eatrVer = reader.ReadByte();
                        if (eatrVer > 0) break;

                        int eatrNumEnums = reader.ReadInt32();
                        for (int i = 0; i < eatrNumEnums; i++)
                        {
                            enumIndexMap[i].EnumFlags = reader.ReadInt32();
                        }
                        int eatrNumSchemas = reader.ReadInt32();
                        for (int i = 0; i < eatrNumSchemas; i++)
                        {
                            schemaIndexMap[i].StructKind = (UsmapStructKind)reader.ReadByte();
                            schemaIndexMap[i].StructOrClassFlags = reader.ReadInt32();
                            int eatrNumProps = reader.ReadInt32();
                            for (int j = 0; j < eatrNumProps; j++)
                            {
                                var flgs = (EPropertyFlags)reader.ReadUInt64();
                                if (j < schemaIndexMap[i].Properties.Count) schemaIndexMap[i].Properties[j].PropertyFlags = flgs;
                            }
                        }

                        if (reader.BaseStream.Position != endPos) throw new FormatException("Failed to parse extension " + extId + ": ended at " + reader.BaseStream.Position + ", expected " + endPos);
                        break;
                    case "ENVP": // Enum Name Value Pairs
                        byte envpVer = reader.ReadByte();
                        if (envpVer > 0) break;

                        int envpNumEnums = reader.ReadInt32();
                        for (int i = 0; i < envpNumEnums; i++)
                        {
                            enumIndexMap[i].Values.Clear();
                            int envpNumEnumEntries = reader.ReadInt32(); // not a byte this time!!!
                            for (int j = 0; j < envpNumEnumEntries; j++)
                            {
                                string envpEntryVal = reader.ReadName();
                                long envpEntryKey = reader.ReadInt64();
                                enumIndexMap[i].Values[envpEntryKey] = envpEntryVal;
                            }
                        }

                        if (reader.BaseStream.Position != endPos) throw new FormatException("Failed to parse extension " + extId + ": ended at " + reader.BaseStream.Position + ", expected " + endPos);
                        break;
                    case "MODL": // traditional list of module paths
                        ushort numModulePaths = reader.ReadUInt16();
                        string[] modulePaths = new string[numModulePaths];
                        for (int i = 0; i < numModulePaths; i++) modulePaths[i] = reader.ReadString();
                        for (int i = 0; i < schemaIndexMap.Length; i++)
                        {
                            schemaIndexMap[i].ModulePath = modulePaths[numModulePaths > byte.MaxValue ? reader.ReadUInt16() : reader.ReadByte()];
                        }

                        if (reader.BaseStream.Position != endPos) throw new FormatException("Failed to parse extension " + extId + ": ended at " + reader.BaseStream.Position + ", expected " + endPos);
                        break;
                    default:
                        break;
                }

                reader.BaseStream.Position = endPos;
            }

            // read extension data if it's present
            FailedExtensions = new List<string>();
            if (reader.BaseStream.Length > reader.BaseStream.Position)
            {
                uint usmapExtensionsMagic = reader.ReadUInt32();
                if (usmapExtensionsMagic == 0x54584543) // "CEXT"
                {
                    UsmapExtensionLayoutVersion layoutVer = (UsmapExtensionLayoutVersion)reader.ReadByte();
                    switch (layoutVer)
                    {
                        case UsmapExtensionLayoutVersion.Initial:
                            int numExtensions = reader.ReadInt32();
                            for (int i = 0; i < numExtensions; i++)
                            {
                                string extId = reader.ReadString(4);
                                uint extLeng = reader.ReadUInt32();
                                long endPos = reader.BaseStream.Position + extLeng;
                                try
                                {
                                    ReadExtension(extId, extLeng);
                                }
                                catch
                                {
                                    FailedExtensions.Add(extId);
                                    reader.BaseStream.Position = endPos;
                                }
                            }
                            break;
                        default:
                            throw new InvalidOperationException("Unknown extension layout version " + layoutVer);
                    }
                }
                else if (usmapExtensionsMagic == 1) // legacy
                {
                    ReadExtension("MODL", (uint)(reader.BaseStream.Length - reader.BaseStream.Position));
                }
            }
        }

        private static bool RefillBuffer(ref Utf8JsonReader reader, ref byte[] buffer, Stream fs, ref long bytesNotInBuffer)
        {
            JsonReaderState state = reader.CurrentState;
            long bytesConsumed = reader.BytesConsumed;
            long numberOfBytesToPreserve = buffer.LongLength - bytesConsumed;
            long numberOfBytesToRead;

            if (bytesConsumed == 0)
            {
                byte[] newBuffer = new byte[buffer.LongLength * 2];
                Array.Copy(buffer, newBuffer, buffer.LongLength);
                numberOfBytesToRead = buffer.LongLength;
                buffer = newBuffer;
            }
            else
            {
                Array.Copy(buffer, bytesConsumed, buffer, 0, numberOfBytesToPreserve);
                numberOfBytesToRead = buffer.LongLength - numberOfBytesToPreserve;
                bytesNotInBuffer += bytesConsumed;
            }

            int bytesRead = fs.Read(buffer, (int)numberOfBytesToPreserve, (int)numberOfBytesToRead);
            if (bytesRead == 0) return false;

            reader = new Utf8JsonReader(buffer.AsSpan(0, (int)(numberOfBytesToPreserve + bytesRead)), bytesRead < numberOfBytesToRead, state);
            return true;
        }

        private bool ReadToken(ref Utf8JsonReader reader, ref byte[] buffer, Stream fs, ref long bytesNotInBuffer)
        {
            while (!reader.Read())
            {
                if (!RefillBuffer(ref reader, ref buffer, fs, ref bytesNotInBuffer)) return false;
            }
            return true;
        }

        private bool SkipToken(ref Utf8JsonReader reader, ref byte[] buffer, Stream fs, ref long bytesNotInBuffer)
        {
            while (!reader.TrySkip())
            {
                if (!RefillBuffer(ref reader, ref buffer, fs, ref bytesNotInBuffer)) return false;
            }
            return true;
        }

        internal static readonly JsonSerializerOptions SerializerOptions = JmapHelper.JmapDefaultOptions();

        private void ReadJMAPUncompressed(Stream fs, bool lazyRead, string path = null)
        {
            EnumMap = new ConcurrentDictionary<string, UsmapEnum>(Environment.ProcessorCount, 8192, AreFNamesCaseInsensitive ? StringComparer.InvariantCultureIgnoreCase : StringComparer.InvariantCulture);
            Schemas = new ConcurrentDictionary<string, UsmapSchema>(Environment.ProcessorCount, 8192, AreFNamesCaseInsensitive ? StringComparer.InvariantCultureIgnoreCase : StringComparer.InvariantCulture);

            byte[] buffer = new byte[1024 * 1024 * 10]; // 10 MB buffer, we assume no object is larger than this
            int bytesRead = fs.Read(buffer);

            long bytesNotInBuffer = 0;
            var reader = new Utf8JsonReader(buffer.AsSpan(0, bytesRead), bytesRead < buffer.Length, state: default);

            while (ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer))
            {
                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    string topLevelName = reader.GetString();
                    switch (topLevelName)
                    {
                        case "metadata":
                            ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer);
                            if (reader.TokenType != JsonTokenType.StartObject) throw new System.Text.Json.JsonException();
                            while (ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer) && reader.TokenType != JsonTokenType.EndObject)
                            {
                                if (reader.TokenType != JsonTokenType.PropertyName) throw new System.Text.Json.JsonException();
                                string metadataEntryName = reader.GetString();
                                ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer);

                                switch (metadataEntryName)
                                {
                                    case "engine_version":
                                        int major = -1;
                                        int minor = -1;

                                        if (reader.TokenType != JsonTokenType.StartObject) throw new System.Text.Json.JsonException();
                                        while (ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer) && reader.TokenType != JsonTokenType.EndObject)
                                        {
                                            if (reader.TokenType != JsonTokenType.PropertyName) throw new System.Text.Json.JsonException();
                                            string engineVersionEntryName = reader.GetString();

                                            switch (engineVersionEntryName)
                                            {
                                                case "major":
                                                    ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer);
                                                    if (reader.TokenType != JsonTokenType.Number) throw new System.Text.Json.JsonException();
                                                    major = reader.GetInt32();
                                                    break;
                                                case "minor":
                                                    ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer);
                                                    if (reader.TokenType != JsonTokenType.Number) throw new System.Text.Json.JsonException();
                                                    minor = reader.GetInt32();
                                                    break;
                                                default:
                                                    SkipToken(ref reader, ref buffer, fs, ref bytesNotInBuffer);
                                                    break;
                                            }
                                        }

                                        if (major >= 0 && minor >= 0)
                                        {
                                            EngineVersion newVersion = EngineVersion.UNKNOWN;
                                            if (major == 4)
                                            {
                                                newVersion = EngineVersion.VER_UE4_0 + minor;
                                            }
                                            else if (major == 5)
                                            {
                                                newVersion = EngineVersion.VER_UE5_0 + minor;
                                            }

                                            if (newVersion != EngineVersion.UNKNOWN)
                                            {
                                                if (Enum.TryParse(Enum.GetName(typeof(EngineVersion), newVersion), out UE4VersionToObjectVersion bridgeVer))
                                                {
                                                    this.FileVersionUE4 = (ObjectVersion)(int)bridgeVer;

                                                    if (Enum.TryParse(Enum.GetName(typeof(EngineVersion), newVersion), out UE5VersionToObjectVersion bridgeVer2))
                                                    {
                                                        this.FileVersionUE5 = (ObjectVersionUE5)(int)bridgeVer2;
                                                    }

                                                    this.CustomVersionContainer = UAsset.GetDefaultCustomVersionContainer(newVersion);
                                                }
                                            }
                                        }
                                        break;
                                    default:
                                        SkipToken(ref reader, ref buffer, fs, ref bytesNotInBuffer);
                                        break;
                                }
                            }
                            break;
                        case "objects":
                            ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer);
                            if (reader.TokenType != JsonTokenType.StartObject) throw new System.Text.Json.JsonException();
                            while (ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer) && reader.TokenType != JsonTokenType.EndObject)
                            {
                                // now at a schema name
                                if (reader.TokenType != JsonTokenType.PropertyName) throw new System.Text.Json.JsonException();
                                string schemaName = reader.GetString();
                                ReadToken(ref reader, ref buffer, fs, ref bytesNotInBuffer);

                                string schemaNameNoPath = schemaName;
                                string modulePath = null;
                                if (schemaName.Contains("."))
                                {
                                    schemaNameNoPath = schemaName.Substring(schemaName.LastIndexOf('.') + 1);
                                    modulePath = schemaName.Substring(0, schemaName.LastIndexOf('.'));
                                }

                                // now at the start of the object, record offset and skip it
                                if (reader.TokenType != JsonTokenType.StartObject) throw new System.Text.Json.JsonException();

                                long bufferPosBefore = reader.TokenStartIndex;
                                long startIdxIfOverflow = reader.BytesConsumed;
                                long offset = bufferPosBefore + bytesNotInBuffer;
                                long bytesNotInBufferBefore = bytesNotInBuffer;
                                SkipToken(ref reader, ref buffer, fs, ref bytesNotInBuffer);

                                // calculate total size. SkipToken can change bytesNotInBuffer (in case of buffer overflow) so we also add the delta here
                                // we also add one to include the end object token "}"
                                long size = reader.TokenStartIndex + bytesNotInBuffer - offset + 1;

                                // we can skip some entries, most notably functions
                                // [cdos (contains "Default__") can be skipped for perf too but we keep them so uag can dump default values]
                                // most performant way to do this is to check the name, want to avoid having to parse the actual JSON
                                bool skipping = false;
                                if (schemaName.Contains(':'))
                                {
                                    skipping = true;
                                }

                                if (!skipping)
                                {
                                    if (lazyRead)
                                    {
                                        // store with offset, size, and path to parse later
                                        Schemas[schemaName] = new UsmapSchema() { Name = schemaNameNoPath, ModulePath = modulePath, JmapPath = path, JmapOffset = offset, JmapSize = size, IsPopulated = false, Parent = this };
                                        EnumMap[schemaName] = new UsmapEnum() { Name = schemaNameNoPath, ModulePath = modulePath, JmapPath = path, JmapOffset = offset, JmapSize = size, IsPopulated = false, Parent = this };
                                        Schemas[schemaNameNoPath] = Schemas[schemaName];
                                        EnumMap[schemaNameNoPath] = EnumMap[schemaName];
                                    }
                                    else
                                    {
                                        // if SkipToken slid the buffer, the data has moved to the start of the buffer and we no longer have the StartObject byte
                                        bool addStartObjectTokenToString = false;
                                        if (bytesNotInBuffer != bytesNotInBufferBefore)
                                        {
                                            // the data is shifted left so that startIdxIfOverflow is now at 0
                                            bufferPosBefore = bufferPosBefore - startIdxIfOverflow;

                                            // we already consumed StartObject, so it didn't get copied over and "{" should be at -1... so we'll have to add an extra "{" token to the start of the span
                                            // we also need to increase buffer pos by 1 and reduce size by 1 to drop the "{" that wasn't copied over
                                            addStartObjectTokenToString = true;
                                            bufferPosBefore++;
                                            size--;
                                        }

                                        Span<byte> tokenData = buffer.AsSpan((int)bufferPosBefore, (int)size);

                                        JmapObjectBase objectBase = null;
                                        if (addStartObjectTokenToString)
                                        {
                                            byte[] prefixed = new byte[size + 1];
                                            prefixed[0] = (byte)'{';
                                            tokenData.CopyTo(prefixed.AsSpan(1));
                                            objectBase = JmapHelper.GetObjectBase(prefixed, SerializerOptions);
                                        }
                                        else
                                        {
                                            objectBase = JmapHelper.GetObjectBase(tokenData, SerializerOptions);
                                        }

                                        // parse full data and store
                                        if (objectBase is JmapEnum)
                                        {
                                            EnumMap[schemaName] = new UsmapEnum() { Name = schemaNameNoPath, ModulePath = modulePath, IsPopulated = false, Parent = this };
                                            EnumMap[schemaName].PopulateIfNeeded(objectBase);
                                            EnumMap[schemaNameNoPath] = EnumMap[schemaName];
                                        }
                                        else
                                        {
                                            Schemas[schemaName] = new UsmapSchema() { Name = schemaNameNoPath, ModulePath = modulePath, IsPopulated = false, Parent = this };
                                            Schemas[schemaName].PopulateIfNeeded(objectBase);
                                            Schemas[schemaNameNoPath] = Schemas[schemaName];
                                        }
                                    }
                                }
                            }
                            break;
                        default:
                            SkipToken(ref reader, ref buffer, fs, ref bytesNotInBuffer); // will skip both name and value
                            break;
                    }
                }
            }
        }

        /// <summary>
        /// Read in a .jmap file from a stream.
        /// </summary>
        /// <param name="strm">Stream referencing the .jmap file.</param>
        /// <param name="lazyRead">Whether or not to use lazy read. If true, schemas will be read from the .json as they are needed, which worsens asset parse time but improves mappings load time.</param>
        /// <param name="path">Path on disk to the original .jmap file. This can be left null if lazyRead is false.</param>
        /// <exception cref="System.Text.Json.JsonException">An error occurred while attempting to parse .jmap JSON.</exception>
        public void ReadJMAP(Stream strm, bool lazyRead, string path = null)
        {
            // check compression algorithms
            Stream fs = null;
            switch (Path.GetExtension(path))
            {
                case ".jmap":
                    // uncompressed
                    fs = strm;
                    break;
                case ".gz":
                    // compressed
                    MemoryStream memStrm = new MemoryStream(1024 * 1024 * 10); // 10 MB estimate, MemoryStream will re-allocate if needed
                    using (var gzipStream = new GZipStream(strm, CompressionMode.Decompress))
                    {
                        gzipStream.CopyTo(memStrm);
                    }
                    memStrm.Seek(0, SeekOrigin.Begin);
                    fs = memStrm;
                    break;
            }

            if (fs == null) throw new InvalidOperationException($"Unable to determine appropriate jmap compression algorithm for file name {Path.GetFileName(path)}");

            ReadJMAPUncompressed(fs, lazyRead, path);
        }

        /// <summary>
        /// Read in a .jmap file from disk.
        /// </summary>
        /// <param name="path">Path to the .jmap file.</param>
        /// <param name="lazyRead">Whether or not to use lazy read. If true, schemas will be read from the .json as they are needed, which worsens asset parse time but improves mappings load time.</param>
        /// <exception cref="System.Text.Json.JsonException">An error occurred while attempting to parse .jmap JSON.</exception>
        public void ReadJMAP(string path, bool lazyRead = false)
        {
            using (FileStream fs = File.OpenRead(path))
            {
                ReadJMAP(fs, lazyRead, path);
            }
        }

        /// <summary>
        /// Patches a .usmap file in-situ to contain versioning info.
        /// </summary>
        /// <param name="usmapPath">The path to the .usmap file to patch.</param>
        /// <param name="newVersion">Engine version to write.</param>
        public static void PatchUsmapWithVersion(string usmapPath, EngineVersion newVersion)
        {
            if (newVersion == EngineVersion.UNKNOWN) return;

            if (!Enum.TryParse(Enum.GetName(typeof(EngineVersion), newVersion), out UE4VersionToObjectVersion bridgeVer)) throw new InvalidOperationException("Invalid engine version specified");
            ObjectVersion ObjectVersion = (ObjectVersion)(int)bridgeVer;

            ObjectVersionUE5 ObjectVersionUE5 = ObjectVersionUE5.UNKNOWN;
            if (Enum.TryParse(Enum.GetName(typeof(EngineVersion), newVersion), out UE5VersionToObjectVersion bridgeVer2)) ObjectVersionUE5 = (ObjectVersionUE5)(int)bridgeVer2;

            List<CustomVersion> CustomVersionContainer = UAsset.GetDefaultCustomVersionContainer(newVersion);

            PatchUsmapWithVersion(usmapPath, ObjectVersion, ObjectVersionUE5, CustomVersionContainer);
        }

        /// <summary>
        /// Patches a .usmap file in-situ to contain versioning info.
        /// </summary>
        /// <param name="usmapPath">The path to the .usmap file to patch.</param>
        /// <param name="ObjectVersion">UE4 object version to write.</param>
        /// <param name="ObjectVersionUE5">UE5 object version to write.</param>
        /// <param name="CustomVersionContainer">Custom version container to write.</param>
        /// <param name="NetCL">NetCL number to write. Defaults to 0.</param>
        public static void PatchUsmapWithVersion(string usmapPath, ObjectVersion ObjectVersion, ObjectVersionUE5 ObjectVersionUE5, List<CustomVersion> CustomVersionContainer, uint NetCL = 0)
        {
            byte[] restOfData = null;
            UsmapVersion ver = UsmapVersion.Initial;
            using (FileStream origStream = File.Open(usmapPath, FileMode.Open))
            {
                UnrealBinaryReader reader = new UnrealBinaryReader(origStream);

                reader.BaseStream.Seek(0, SeekOrigin.Begin);
                ushort fileSignature = reader.ReadUInt16();
                if (fileSignature != Usmap.USMAP_MAGIC) throw new FormatException(".usmap: File signature mismatch");

                ver = (UsmapVersion)reader.ReadByte();
                if (ver < UsmapVersion.Initial || ver > UsmapVersion.Latest) throw new FormatException(".usmap: Unknown file version " + ver);
                if (ver >= UsmapVersion.PackageVersioning)
                {
                    bool bHasVersioning = reader.ReadBooleanInt();
                    if (bHasVersioning)
                    {
                        reader.ReadUInt32();
                        reader.ReadUInt32();
                        reader.ReadCustomVersionContainer(ECustomVersionSerializationFormat.Optimized);
                        reader.ReadUInt32();
                    }
                }

                restOfData = reader.ReadBytes((int)(reader.BaseStream.Length - reader.BaseStream.Position));
            }

            if (ver < UsmapVersion.PackageVersioning) ver = UsmapVersion.PackageVersioning;

            using (FileStream origStream = File.Open(usmapPath, FileMode.Create))
            {
                UnrealBinaryWriter writer = new UnrealBinaryWriter(origStream);

                writer.Seek(0, SeekOrigin.Begin);
                writer.Write(Usmap.USMAP_MAGIC);
                writer.Write((byte)ver);
                writer.WriteBooleanInt(true); // bHasVersioning
                writer.Write((uint)ObjectVersion);
                writer.Write((uint)ObjectVersionUE5);
                writer.WriteCustomVersionContainer(ECustomVersionSerializationFormat.Optimized, CustomVersionContainer);
                writer.Write(NetCL);
                writer.Write(restOfData);
            }
        }

        /// <summary>
        /// Reads a .usmap or .jmap file from disk and initializes a new instance of the <see cref="Usmap"/> class to store its data in memory.
        /// </summary>
        /// <param name="path">The path of the file file on disk that this instance will read from.</param>
        /// <exception cref="FormatException">Throw when the file cannot be parsed correctly.</exception>
        public Usmap(string path)
        {
            this.FilePath = path;
            if (Path.GetExtension(path) == ".jmap")
            {
                ReadJMAP(path, true); // lazy read jmap by default
            }
            else if (path.EndsWith(".jmap.gz"))
            {
                ReadJMAP(path, false); // can't lazy read .jmap.gz
            }
            else
            {
                ReadUSMAP(PathToReader(path));
            }
        }

        /// <summary>
        /// Reads a .usmap file from a UsmapBinaryReader and initializes a new instance of the <see cref="Usmap"/> class to store its data in memory.
        /// </summary>
        /// <param name="reader">The file's UsmapBinaryReader that this instance will read from.</param>
        /// <exception cref="FormatException">Throw when the asset cannot be parsed correctly.</exception>
        public Usmap(UsmapBinaryReader reader)
        {
            ReadUSMAP(reader);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Usmap"/> class. This instance will store no data and does not represent any file in particular until the <see cref="ReadUSMAP(UsmapBinaryReader)"/> or <see cref="ReadJMAP(string, bool)"/> method is manually called.
        /// </summary>
        public Usmap()
        {

        }
    }
}
