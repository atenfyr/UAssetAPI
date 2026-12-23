using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using UAssetAPI.Unversioned;

namespace UAssetAPI.Tests
{
    [TestClass]
    public class AssetUnitTests
    {
        private static string TestFolder = "TestAssets";

        /// <summary>
        /// Checks if two files have the same binary data.
        /// </summary>
        public void VerifyBinaryEquality(string file1, string file2)
        {
            if (file1 == file2) return;

            var f1 = File.ReadAllBytes(file1);
            var f2 = File.ReadAllBytes(file2);
            Assert.IsTrue(f1.SequenceEqual(f2));
        }

        /// <summary>
        /// Asserts that all exports in an asset have parsed correctly.
        /// </summary>
        /// <param name="tester">The asset to test.</param>
        public void AssertAllExportsParsedCorrectly(UAsset tester)
        {
            //Assert.IsTrue(tester.OtherAssetsFailedToAccess == null || tester.OtherAssetsFailedToAccess.Count == 0, $"OtherAssetsFailedToAccess in '{tester.FilePath}' is not empty: '{string.Join(", ", tester.OtherAssetsFailedToAccess)}'");
            foreach (Export testExport in tester.Exports)
            {
                Assert.IsFalse(testExport is RawExport, $"Export '{testExport.ObjectName}' in '{tester.FilePath}' was not parsed correctly (RawExport)");
                if (testExport is FunctionExport funcExport)
                {
                    Assert.IsNotNull(funcExport.ScriptBytecode, $"FunctionExport '{testExport.ObjectName}' in '{tester.FilePath}' has null ScriptBytecode (failed to parse Kismet bytecode)");
                }
            }
        }

        /// <summary>
        /// Retrieves all the test assets in a particular folder.
        /// </summary>
        /// <param name="folder">The folder to check for test assets.</param>
        /// <returns>An array of paths to assets that should be tested.</returns>
        public string[] GetAllTestAssets(string folder)
        {
            List<string> allFilesToTest = Directory.GetFiles(folder, "*.uasset", SearchOption.AllDirectories).ToList();
            allFilesToTest.AddRange(Directory.GetFiles(folder, "*.umap", SearchOption.AllDirectories));
            return allFilesToTest.ToArray();
        }

        /// <summary>
        /// Tests <see cref="FSoftObjectPath"/> equality functionality including IEquatable implementation.
        /// </summary>
        [TestMethod]
        public void TestFSoftObjectPathEquality()
        {
            // Create a dummy asset for FName construction
            var dummyAsset = new UAsset(Path.Combine(TestFolder, "TestManyAssets", "Astroneer", "Augment_BroadBrush.uasset"), EngineVersion.VER_UE4_23);

            // Create test instances
            var packageName1 = new FName(dummyAsset, "TestPackage");
            var assetName1 = new FName(dummyAsset, "TestAsset");
            var subPath1 = new FString("SubPath1");

            var packageName2 = new FName(dummyAsset, "TestPackage");
            var assetName2 = new FName(dummyAsset, "TestAsset");
            var subPath2 = new FString("SubPath1");

            var packageName3 = new FName(dummyAsset, "DifferentPackage");
            var assetName3 = new FName(dummyAsset, "DifferentAsset");
            var subPath3 = new FString("SubPath2");

            var path1 = new FSoftObjectPath(packageName1, assetName1, subPath1);
            var path2 = new FSoftObjectPath(packageName2, assetName2, subPath2); // Same values
            var path3 = new FSoftObjectPath(packageName3, assetName3, subPath3); // Different values
            var path4 = new FSoftObjectPath(packageName1, assetName1, null); // Null subpath

            // Test IEquatable<FSoftObjectPath>.Equals
            Assert.IsTrue(path1.Equals(path2), "Equal paths should return true with typed Equals");
            Assert.IsTrue(path2.Equals(path1), "Equal paths should return true with typed Equals (symmetry)");
            Assert.IsFalse(path1.Equals(path3), "Different paths should return false with typed Equals");
            Assert.IsFalse(path1.Equals(path4), "Paths with different subpaths should return false with typed Equals");

            // Test object.Equals
            Assert.IsTrue(path1.Equals((object)path2), "Equal paths should return true with object Equals");
            Assert.IsFalse(path1.Equals((object)path3), "Different paths should return false with object Equals");
            Assert.IsFalse(path1.Equals(null), "Path should not equal null");
            Assert.IsFalse(path1.Equals("string"), "Path should not equal different type");

            // Test == operator
            Assert.IsTrue(path1 == path2, "Equal paths should return true with == operator");
            Assert.IsFalse(path1 == path3, "Different paths should return false with == operator");

            // Test != operator
            Assert.IsFalse(path1 != path2, "Equal paths should return false with != operator");
            Assert.IsTrue(path1 != path3, "Different paths should return true with != operator");

            // Test GetHashCode consistency
            Assert.IsTrue(path1.GetHashCode() == path2.GetHashCode(), "Equal paths should have equal hash codes");

            // Test with null values
            var pathWithNullPackage = new FSoftObjectPath(new FTopLevelAssetPath(null, assetName1), subPath1);
            var pathWithNullAsset = new FSoftObjectPath(new FTopLevelAssetPath(packageName1, null), subPath1);
            var pathWithNullSubPath = new FSoftObjectPath(packageName1, assetName1, null);

            Assert.IsFalse(path1.Equals(pathWithNullPackage), "Paths with null package should not equal non-null");
            Assert.IsFalse(path1.Equals(pathWithNullAsset), "Paths with null asset should not equal non-null");
            Assert.IsFalse(path1.Equals(pathWithNullSubPath), "Paths with null subpath should not equal non-null");

            // Test null equality
            var pathAllNull = new FSoftObjectPath(new FTopLevelAssetPath(null, null), null);
            var pathAllNull2 = new FSoftObjectPath(new FTopLevelAssetPath(null, null), null);
            Assert.IsTrue(pathAllNull.Equals(pathAllNull2), "Paths with all null values should be equal");

            // Test partial equality scenarios
            var pathSamePackageAsset = new FSoftObjectPath(new FTopLevelAssetPath(packageName1, assetName1), subPath3);
            Assert.IsFalse(path1.Equals(pathSamePackageAsset), "Paths with same package/asset but different subpath should not be equal");

            var pathSamePackageSubPath = new FSoftObjectPath(new FTopLevelAssetPath(packageName1, assetName3), subPath1);
            Assert.IsFalse(path1.Equals(pathSamePackageSubPath), "Paths with same package/subpath but different asset should not be equal");

            var pathSameAssetSubPath = new FSoftObjectPath(new FTopLevelAssetPath(packageName3, assetName1), subPath1);
            Assert.IsFalse(path1.Equals(pathSameAssetSubPath), "Paths with same asset/subpath but different package should not be equal");
        }

        /// <summary>
        /// Tests <see cref="FName.ToString"/> and <see cref="FName.FromString"/>.
        /// </summary>
        [TestMethod]
        public void TestNameConstruction()
        {
            var dummyAsset = new UAsset(Path.Combine(TestFolder, "TestManyAssets", "Astroneer", "Augment_BroadBrush.uasset"), EngineVersion.VER_UE4_23);

            FName test = FName.FromString(dummyAsset, "HelloWorld_0");
            Assert.IsTrue(test.Value.Value == "HelloWorld" && test.Number == 1);
            Assert.IsTrue(test.ToString() == "HelloWorld_0");

            test = FName.FromString(dummyAsset, "5_72");
            Assert.IsTrue(test.Value.Value == "5" && test.Number == 73);
            Assert.IsTrue(test.ToString() == "5_72");

            test = FName.FromString(dummyAsset, "_3");
            Assert.IsTrue(test.Value.Value == "_3" && test.Number == 0);
            Assert.IsTrue(test.ToString() == "_3");

            test = FName.FromString(dummyAsset, "hi_");
            Assert.IsTrue(test.Value.Value == "hi_" && test.Number == 0);
            Assert.IsTrue(test.ToString() == "hi_");

            test = FName.FromString(dummyAsset, "hi_01");
            Assert.IsTrue(test.Value.Value == "hi_01" && test.Number == 0);
            Assert.IsTrue(test.ToString() == "hi_01");

            test = FName.FromString(dummyAsset, "hi_10");
            Assert.IsTrue(test.Value.Value == "hi" && test.Number == 11);
            Assert.IsTrue(test.ToString() == "hi_10");

            test = FName.FromString(dummyAsset, "blah");
            Assert.IsTrue(test.Value.Value == "blah" && test.Number == 0);
            Assert.IsTrue(test.ToString() == "blah");

            test = new FName(dummyAsset, "HelloWorld", 2);
            Assert.IsTrue(test.ToString() == "HelloWorld_1");

            test = new FName(dummyAsset, "HelloWorld", 0);
            Assert.IsTrue(test.ToString() == "HelloWorld");
        }

        /// <summary>
        /// Tests modifying values within the class default object of an asset.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestCDOModification()
        {
            var tester = new UAsset(Path.Combine(TestFolder, "TestManyAssets", "Astroneer", "Augment_BroadBrush.uasset"), EngineVersion.VER_UE4_23);
            Assert.IsTrue(tester.VerifyBinaryEquality());

            NormalExport cdoExport = null;
            foreach (Export testExport in tester.Exports)
            {
                if (testExport.ObjectFlags.HasFlag(EObjectFlags.RF_ClassDefaultObject))
                {
                    cdoExport = (NormalExport)testExport;
                    break;
                }
            }
            Assert.IsNotNull(cdoExport);

            cdoExport["PickupActor"] = new ObjectPropertyData() { Value = FPackageIndex.FromRawIndex(0) };

            Assert.IsTrue(cdoExport["PickupActor"] is ObjectPropertyData);
            Assert.IsTrue(((ObjectPropertyData)cdoExport["PickupActor"]).Value.Index == 0);
        }

        /// <summary>
        /// MapProperties contain no easy way to determine the type of structs within them.
        /// For C++ classes, it is impossible without access to the headers, but for blueprint classes, the correct serialization is contained within the UClass.
        /// In this test, we take an asset with custom struct serialization in a map and extract data from the ClassExport in order to determine the correct serialization for the structs.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestCustomSerializationStructsInMap()
        {
            var tester = new UAsset(Path.Combine(TestFolder, "TestCustomSerializationStructsInMap", "wtf.uasset"), EngineVersion.VER_UE4_25);
            Assert.IsTrue(tester.VerifyBinaryEquality());

            // Get the map property in export 2
            Export exportTwo = FPackageIndex.FromRawIndex(2).ToExport(tester);
            Assert.IsTrue(exportTwo is NormalExport);

            NormalExport exportTwoNormal = (NormalExport)exportTwo;

            var mapPropertyName = FName.FromString(tester, "KekWait");
            MapPropertyData testMap = exportTwoNormal[mapPropertyName] as MapPropertyData;
            Assert.IsNotNull(testMap);
            Assert.IsTrue(testMap == exportTwoNormal[mapPropertyName.Value.Value]);

            // Get the first entry of the map
            StructPropertyData entryKey = testMap?.Value?.Keys?.ElementAt(0) as StructPropertyData;
            StructPropertyData entryValue = testMap?.Value?[0] as StructPropertyData;
            Assert.IsNotNull(entryKey?.Value?[0]);
            Assert.IsNotNull(entryValue?.Value?[0]);

            // Check that the properties are correct
            Assert.IsTrue(entryKey.Value[0] is VectorPropertyData);
            Assert.IsTrue(entryValue.Value[0] is LinearColorPropertyData);
        }

        /// <summary>
        /// In this test, we examine a cooked asset that has been modified by an external tool.
        /// As a result of external modification, the asset now has new name map entries whose hashes were left empty.
        /// Binary equality is expected. Expected behavior is for UAssetAPI to detect this and override its normal hash algorithm.
        /// </summary>
        [TestMethod]
        public void TestImproperNameMapHashes()
        {
            var tester = new UAsset(Path.Combine(TestFolder, "TestImproperNameMapHashes", "OC_Gatling_DamageB_B.uasset"), EngineVersion.VER_UE4_25);
            Assert.IsTrue(tester.VerifyBinaryEquality());

            Dictionary<string, bool> testingEntries = new Dictionary<string, bool>();
            testingEntries["/Game/WeaponsNTools/GatlingGun/Overclocks/OC_BonusesAndPenalties/OC_Bonus_MovmentBonus_150p"] = false;
            testingEntries["/Game/WeaponsNTools/GatlingGun/Overclocks/OC_BonusesAndPenalties/OC_Bonus_MovmentBonus_150p.OC_Bonus_MovmentBonus_150p"] = false;

            foreach (KeyValuePair<FString, uint> overrideHashes in tester.OverrideNameMapHashes)
            {
                if (testingEntries.ContainsKey(overrideHashes.Key.Value))
                {
                    Assert.IsTrue(overrideHashes.Value == 0);
                    testingEntries[overrideHashes.Key.Value] = true;
                }
            }

            foreach (KeyValuePair<string, bool> testingEntry in testingEntries)
            {
                Assert.IsTrue(testingEntry.Value);
            }
        }

        /// <summary>
        /// In this test, we examine a cooked asset that has been modified by an external tool.
        /// As a result of external modification, two identical entries now exist in the name map, which never occurs in assets cooked by the Unreal Engine.
        /// Binary equality is not expected, but the asset must successfully parse anyways.
        /// </summary>
        [TestMethod]
        public void TestDuplicateNameMapEntries()
        {
            var tester = new UAsset(Path.Combine(TestFolder, "TestDuplicateNameMapEntries", "BIOME_AzureWeald.uasset"), EngineVersion.VER_UE4_25);

            // Make sure a duplicate entry actually exists
            bool duplicatesExist = false;
            Dictionary<string, bool> enumeratedEntries = new Dictionary<string, bool>();
            foreach (FString entry in tester.GetNameMapIndexList())
            {
                if (enumeratedEntries.ContainsKey(entry.Value) && enumeratedEntries[entry.Value])
                {
                    duplicatesExist = true;
                    break;
                }
                enumeratedEntries[entry.Value] = true;
            }
            Assert.IsTrue(duplicatesExist);

            // Make sure all exports parsed correctly
            AssertAllExportsParsedCorrectly(tester);
        }

        /// <summary>
        /// In this test, we have an asset with a few properties that UAssetAPI has no serialization for. (The properties do not actually exist in the engine itself, so this is expected behavior.)
        /// UAssetAPI must fallback to UnknownPropertyType to parse the asset correctly and maintain binary equality.
        /// </summary>
        [TestMethod]
        public void TestUnknownProperties()
        {
            var tester = new UAsset(Path.Combine(TestFolder, "TestUnknownProperties", "BP_DetPack_Charge.uasset"), EngineVersion.VER_UE4_25);
            Assert.IsTrue(tester.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester);

            // Check that only the expected unknown properties are present
            Dictionary<string, bool> newUnknownProperties = new Dictionary<string, bool>();
            newUnknownProperties.Add("GarbagePropty", false);
            newUnknownProperties.Add("EvenMoreGarbageTestingPropertyy", false);

            foreach (Export testExport in tester.Exports)
            {
                if (testExport is NormalExport normalTestExport)
                {
                    foreach (PropertyData prop in normalTestExport.Data)
                    {
                        if (prop is UnknownPropertyData unknownProp)
                        {
                            string serializingType = unknownProp?.SerializingPropertyType?.Value;
                            Assert.AreNotEqual(serializingType, null);
                            Assert.IsTrue(newUnknownProperties.ContainsKey(serializingType));
                            newUnknownProperties[serializingType] = true;
                        }
                    }
                }
            }

            foreach (KeyValuePair<string, bool> entry in newUnknownProperties)
            {
                Assert.IsTrue(entry.Value);
            }
        }

        private void TestManyAssetsSubsection(string game, EngineVersion version, Usmap mappings = null, GameSpecificOverride gsOverride = GameSpecificOverride.None)
        {
            string[] allTestingAssets = GetAllTestAssets(Path.Combine(TestFolder, "TestManyAssets", game));
            foreach (string assetPath in allTestingAssets)
            {
                Console.WriteLine(assetPath);
                var tester = new UAsset(assetPath, version, mappings, CustomSerializationFlags.None, gsOverride);
                Assert.IsTrue(tester.VerifyBinaryEquality());
                AssertAllExportsParsedCorrectly(tester);
                Console.WriteLine(tester.GetEngineVersion());
            }
        }

        private void TestSubsection(string game, string mainFolder, string subFolder, EngineVersion version, Usmap mappings = null, GameSpecificOverride gsOverride = GameSpecificOverride.None)
        {
            string[] allTestingAssets = GetAllTestAssets(Path.Combine(mainFolder, subFolder, game));
            foreach (string assetPath in allTestingAssets)
            {
                Console.WriteLine(assetPath);
                var tester = new UAsset(assetPath, version, mappings, CustomSerializationFlags.None, gsOverride);
                Assert.IsTrue(tester.VerifyBinaryEquality());
                AssertAllExportsParsedCorrectly(tester);
                Console.WriteLine(tester.GetEngineVersion());
            }
        }

        /// <summary>
        /// Tests the GUID/string conversion operations to ensure that they match the Unreal implementation.
        /// </summary>
        [TestMethod]
        public void TestGUIDs()
        {
            string input = "{CF873D05-4977-597A-F120-7F9F90B1ED09}";
            Guid test = input.ConvertToGUID();
            Assert.IsTrue(test.ConvertToString() == input);
            Assert.IsTrue(test.ToByteArray().SequenceEqual(UAPUtils.ConvertHexStringToByteArray("05 3D 87 CF 7A 59 77 49 9F 7F 20 F1 09 ED B1 90")));
        }

        /// <summary>
        /// In this test, we examine a variety of assets from different games and ensure that they parse correctly and maintain binary equality.
        /// </summary>
        [TestMethod]
        public void TestManyAssets()
        {
            TestManyAssetsSubsection("Biodigital", EngineVersion.VER_UE4_14);
            TestManyAssetsSubsection("SnakePass", EngineVersion.VER_UE4_14);
            TestManyAssetsSubsection("Tekken", EngineVersion.VER_UE4_14);
            TestManyAssetsSubsection("MidAir", EngineVersion.VER_UE4_17);
            TestManyAssetsSubsection("MutantYearZero", EngineVersion.VER_UE4_17);
            TestManyAssetsSubsection("Bloodstained", EngineVersion.VER_UE4_18);
            TestManyAssetsSubsection("BurningDaylight", EngineVersion.VER_UE4_18);
            TestManyAssetsSubsection("CodeVein", EngineVersion.VER_UE4_18);
            TestManyAssetsSubsection("Liminal", EngineVersion.VER_UE4_18);
            TestManyAssetsSubsection("ToTheCore", EngineVersion.VER_UE4_18);
            TestManyAssetsSubsection("TheBeastInside", EngineVersion.VER_UE4_19);
            TestManyAssetsSubsection("TheOccupation", EngineVersion.VER_UE4_19);
            TestManyAssetsSubsection("Astroneer", EngineVersion.VER_UE4_23);
            TestManyAssetsSubsection("StarlitSeason", EngineVersion.VER_UE4_24);
            TestManyAssetsSubsection("MISC_426", EngineVersion.VER_UE4_26);
            TestManyAssetsSubsection("VERSIONED", EngineVersion.UNKNOWN);

            // traditional, NOT zen/io store. includes unversioned properties
            TestManyAssetsSubsection("LiesOfP", EngineVersion.VER_UE4_27, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "LiesOfP", "LiesOfP.usmap")));
            TestManyAssetsSubsection("Palia", EngineVersion.VER_UE5_1, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "Palia", "Palia.usmap")));
            TestManyAssetsSubsection("F1Manager2023", EngineVersion.VER_UE5_1, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "F1Manager2023", "F1Manager2023.usmap")));
            TestManyAssetsSubsection("Palworld", EngineVersion.VER_UE5_1, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "Palworld", "Palworld.usmap")));
            TestManyAssetsSubsection("Clay", EngineVersion.VER_UE5_1, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "Clay", "Clay.usmap")));
            TestManyAssetsSubsection("SN2", EngineVersion.VER_UE5_6, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "SN2", "SN2.usmap"))); // BP_SN2PlayerController tests plugin asset fetch
            TestManyAssetsSubsection("Bellwright", EngineVersion.VER_UE5_6, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "Bellwright", "Bellwright.usmap"))); // FInstancedStruct
        }

        /// <summary>
        /// Tests assets using different jmap files for mappings.
        /// </summary>
        [TestMethod]
        public void TestJMAP()
        {
            TestManyAssetsSubsection("Clay", EngineVersion.VER_UE5_1, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "Clay", "Clay_unminified.jmap")));
            TestManyAssetsSubsection("Clay", EngineVersion.VER_UE5_1, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "Clay", "Clay_minified.jmap")));
            TestManyAssetsSubsection("Clay", EngineVersion.VER_UE5_1, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "Clay", "Clay.jmap.gz")));
            TestManyAssetsSubsection("SN2", EngineVersion.UNKNOWN, new Usmap(Path.Combine(TestFolder, "TestManyAssets", "SN2", "SN2.jmap.gz"))); // test of jmap version auto-fill
        }

        /// <summary>
        /// In this test, we examine and modify a DataTable to ensure that it parses correctly and maintains binary equality.
        /// </summary>
        [TestMethod]
        public void TestDataTables()
        {
            var assetPath = Path.Combine(TestFolder, "TestManyAssets", "Bloodstained", "PB_DT_RandomizerRoomCheck.uasset");
            var tester = new UAsset(assetPath, EngineVersion.VER_UE4_18);
            Assert.IsTrue(tester.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester);
            Assert.IsTrue(tester.Exports.Count == 1);

            var ourDataTableExport = tester.Exports[0] as DataTableExport;
            var ourTable = ourDataTableExport?.Table;
            Assert.IsNotNull(ourTable);

            // Check out the first entry to make sure it's parsing alright, and flip all the flags for later testing
            StructPropertyData firstEntry = ourTable.Data[0];

            bool didFindTestName = false;
            for (int i = 0; i < firstEntry.Value.Count; i++)
            {
                var propData = firstEntry.Value[i];
                Console.WriteLine(i + ": " + propData.Name + ", " + propData.PropertyType);
                if (propData.Name == new FName(tester, "AcceleratorANDDoubleJump")) didFindTestName = true;
                if (propData is BoolPropertyData boolProp) boolProp.Value = !boolProp.Value;
            }
            Assert.IsTrue(didFindTestName);

            // Save the modified table
            tester.Write(Path.Combine(TestFolder, "MODIFIED.uasset"));

            // Load the modified table back in and make sure we're good
            var tester2 = new UAsset(Path.Combine(TestFolder, "MODIFIED.uasset"), EngineVersion.VER_UE4_18);
            Assert.IsTrue(tester2.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester2);
            Assert.IsTrue(tester2.Exports.Count == 1);

            // Flip the flags back to what they originally were
            firstEntry = (tester2.Exports[0] as DataTableExport)?.Table?.Data?[0];
            Assert.IsNotNull(firstEntry);
            for (int i = 0; i < firstEntry.Value.Count; i++)
            {
                if (firstEntry.Value[i] is BoolPropertyData boolProp) boolProp.Value = !boolProp.Value;
            }

            // Save and check that it's binary equal to what we originally had
            tester2.Write(tester2.FilePath);
            Assert.IsTrue(File.ReadAllBytes(assetPath).SequenceEqual(File.ReadAllBytes(Path.Combine(TestFolder, "MODIFIED.uasset"))));
        }

        private void TestJsonOnFile(string file, EngineVersion version, string subFolder = "TestJson", string mappingsFile = null)
        {
            Usmap mappings = string.IsNullOrEmpty(mappingsFile) ? null : new Usmap(Path.Combine(TestFolder, subFolder, mappingsFile));

            Console.WriteLine(file);
            var tester = new UAsset(Path.Combine(TestFolder, subFolder, file), version, mappings);
            Assert.IsTrue(tester.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester);

            string jsonSerializedAsset = tester.SerializeJson();
            File.WriteAllText(Path.Combine(TestFolder, subFolder, "raw.json"), jsonSerializedAsset);

            var tester2 = UAsset.DeserializeJson(File.ReadAllText(Path.Combine(TestFolder, subFolder, "raw.json")));
            tester2.Mappings = mappings;
            tester2.Write(Path.Combine(TestFolder, subFolder, "MODIFIED.uasset"));

            // For the assets we're testing binary equality is maintained and can be used as a metric of success, but binary equality is not guaranteed for all assets
            Assert.IsTrue(File.ReadAllBytes(Path.Combine(TestFolder, subFolder, file)).SequenceEqual(File.ReadAllBytes(Path.Combine(TestFolder, subFolder, "MODIFIED.uasset"))));
        }

        /// <summary>
        /// In this test, we serialize some assets to JSON and back to test if the JSON serialization system is functional.
        /// </summary>
        [TestMethod]
        public void TestJson()
        {
            TestJsonOnFile("PB_DT_RandomizerRoomCheck.uasset", EngineVersion.VER_UE4_18, Path.Combine("TestManyAssets", "Bloodstained"));
            TestJsonOnFile("m02VIL_004_Gimmick.umap", EngineVersion.VER_UE4_18, Path.Combine("TestManyAssets", "Bloodstained"));
            TestJsonOnFile("Staging_T2.umap", EngineVersion.VER_UE4_23, Path.Combine("TestManyAssets", "Astroneer"));
            TestJsonOnFile("Items.uasset", EngineVersion.VER_UE4_23); // string table
            TestJsonOnFile("ABP_SMG_A.uasset", EngineVersion.VER_UE4_25);
            TestJsonOnFile("WPN_LockOnRifle.uasset", EngineVersion.VER_UE4_25);
            TestJsonOnFile("Map_FrontEnd_Hotel_LS_Night.umap", EngineVersion.VER_UE4_27);
            TestJsonOnFile("AssetDatabase_AutoGenerated.uasset", EngineVersion.VER_UE4_27);
            TestJsonOnFile("RaceSimDataAsset.uasset", EngineVersion.VER_UE4_27);
            TestJsonOnFile("TurboAcres_Environment.uasset", EngineVersion.VER_UE4_27);
            TestJsonOnFile("MGA_HeavyWeapon_Parent.uasset", EngineVersion.VER_UE4_25, "TestJson", "Outriders.usmap");
            TestJsonOnFile("Atlas_6x4_Semi.uasset", EngineVersion.VER_UE5_5, "TestJson", "MotorTown.usmap");

            var path5_7 = Path.Combine("TestEditorUE5_7", "Blueprints");
            TestJsonOnFile("BP_FirstPersonCameraManager.uasset", EngineVersion.VER_UE5_7, path5_7);
            TestJsonOnFile("BP_FirstPersonCharacter.uasset", EngineVersion.VER_UE5_7, path5_7);
            TestJsonOnFile("BP_FirstPersonGameMode.uasset", EngineVersion.VER_UE5_7, path5_7);
            TestJsonOnFile("BP_FirstPersonPlayerController.uasset", EngineVersion.VER_UE5_7, path5_7);
            TestJsonOnFile("BP_FP_CameraManager.uasset", EngineVersion.VER_UE5_7, path5_7);
        }

        /// <summary>
        /// In this test, we add a new property called "CoolProperty" in the tests assembly to test whether or not PropertyData-inheriting classes in dependent assemblies are registered by UAssetAPI.
        /// </summary>
        /// <see cref="CoolPropertyData"/>
        [TestMethod]
        public void TestCustomProperty()
        {
            var tester = new UAsset(Path.Combine(TestFolder, "TestCustomProperty", "AlternateStartActor.uasset"), EngineVersion.VER_UE4_23);
            Assert.IsTrue(tester.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester);

            // Make sure that there are no unknown properties, and that there is at least one CoolProperty with a value of 72
            bool hasCoolProperty = false;
            foreach (Export testExport in tester.Exports)
            {
                if (testExport is NormalExport normalTestExport)
                {
                    foreach (PropertyData prop in normalTestExport.Data)
                    {
                        Assert.IsFalse(prop is UnknownPropertyData);
                        if (prop is CoolPropertyData coolProp)
                        {
                            hasCoolProperty = true;
                            Assert.IsTrue(coolProp.Value == 72);
                        }
                    }
                }
            }
            Assert.IsTrue(hasCoolProperty);
        }

        /// <summary>
        /// In this test, we verify that Ace Combat 7 decryption works.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestACE7()
        {
            // Create copies of original files
            foreach (var path in Directory.GetFiles(Path.Combine(TestFolder, "TestACE7"), "*.*"))
            {
                File.Copy(path, path + ".bak", true);
            }

            // Decrypt them
            var decrypter = new AC7Decrypt();
            decrypter.Decrypt(Path.Combine(TestFolder, "TestACE7", "plwp_6aam_a0.uasset"), Path.Combine(TestFolder, "TestACE7", "plwp_6aam_a0.uasset"));
            decrypter.Decrypt(Path.Combine(TestFolder, "TestACE7", "ex02_IGC_03_Subtitle.uasset"), Path.Combine(TestFolder, "TestACE7", "ex02_IGC_03_Subtitle.uasset"));

            // Verify the files can be parsed
            var tester = new UAsset(Path.Combine(TestFolder, "TestACE7", "plwp_6aam_a0.uasset"), EngineVersion.VER_UE4_18);
            Assert.IsTrue(tester.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester);

            tester = new UAsset(Path.Combine(TestFolder, "TestACE7", "ex02_IGC_03_Subtitle.uasset"), EngineVersion.VER_UE4_18);
            Assert.IsTrue(tester.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester);

            // Encrypt them
            decrypter.Encrypt(Path.Combine(TestFolder, "TestACE7", "plwp_6aam_a0.uasset"), Path.Combine(TestFolder, "TestACE7", "plwp_6aam_a0.uasset"));
            decrypter.Encrypt(Path.Combine(TestFolder, "TestACE7", "ex02_IGC_03_Subtitle.uasset"), Path.Combine(TestFolder, "TestACE7", "ex02_IGC_03_Subtitle.uasset"));

            // Verify binary equality
            foreach (var path in Directory.GetFiles(Path.Combine(TestFolder, "TestACE7"), "*.bak"))
            {
                VerifyBinaryEquality(path, path.Substring(0, path.Length - 4));
            }
        }

        /// <summary>
        /// In this test, we verify that material assets parses correctly and maintains binary equality.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestMaterials()
        {
            // Verify the files can be parsed
            var tester = new UAsset(Path.Combine(TestFolder, "TestMaterials", "M_COM_DetailMaster_B.uasset"), EngineVersion.VER_UE4_18);
            Assert.IsTrue(tester.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester);

            tester = new UAsset(Path.Combine(TestFolder, "TestMaterials", "as_mt_base.uasset"), EngineVersion.VER_UE4_20);
            Assert.IsTrue(tester.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester);
        }

        /// <summary>
        /// In this test, we are trying to read a source asset.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestEditorAssets()
        {
            var soundClass = new UAsset(Path.Combine(TestFolder, "TestEditorAssets", "TestSoundClass.uasset"), EngineVersion.VER_UE4_27);
            Assert.IsTrue(soundClass.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(soundClass);

            var material = new UAsset(Path.Combine(TestFolder, "TestEditorAssets", "TestMaterial.uasset"), EngineVersion.VER_UE4_27);
            Assert.IsTrue(material.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(material);

            var blueprint = new UAsset(Path.Combine(TestFolder, "TestEditorAssets", "TestActorBP.uasset"), EngineVersion.VER_UE4_27);
            Assert.IsTrue(blueprint.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(blueprint);
        }

        /// <summary>
        /// In this test, we test several traditional assets specifically from Unreal Engine 5.3 games.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestTraditionalUE5_3()
        {
            TestSubsection("Engine", TestFolder, "TestUE5_3", EngineVersion.VER_UE5_3, new Usmap(Path.Combine(TestFolder, "TestUE5_3", "Engine", "Engine.usmap")));
            TestSubsection("RON", TestFolder, "TestUE5_3", EngineVersion.VER_UE5_3, new Usmap(Path.Combine(TestFolder, "TestUE5_3", "RON", "ReadyOrNot.usmap")));
        }

        /// <summary>
        /// In this test, we test several traditional assets specifically from Unreal Engine 5.4 games.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestTraditionalUE5_4()
        {
            TestSubsection("BlankGame", TestFolder, "TestUE5_4", EngineVersion.VER_UE5_4, new Usmap(Path.Combine(TestFolder, "TestUE5_4", "BlankGame", "BlankGame_Dumper-7.usmap")));
            TestSubsection("Bellwright", TestFolder, "TestUE5_4", EngineVersion.VER_UE5_4, new Usmap(Path.Combine(TestFolder, "TestUE5_4", "Bellwright", "Bellwright.usmap")));
            TestSubsection("TheForeverWinter", TestFolder, "TestUE5_4", EngineVersion.VER_UE5_4, new Usmap(Path.Combine(TestFolder, "TestUE5_4", "TheForeverWinter", "TheForeverWinter.usmap")));
            TestSubsection("Billiards", TestFolder, "TestUE5_4", EngineVersion.VER_UE5_4, new Usmap(Path.Combine(TestFolder, "TestUE5_4", "Billiards", "5.4.3-34507850+++UE5+Release-5.4-DeepSpace7.usmap")));
            TestSubsection("JOY", TestFolder, "TestUE5_4", EngineVersion.VER_UE5_4, new Usmap(Path.Combine(TestFolder, "TestUE5_4", "JOY", "5.4.3-34507850+++UE5+Release-5.4-JOY.usmap")));
        }

        /// <summary>
        /// In this test, we test several traditional assets specifically from Unreal Engine 5.5 games.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestTraditionalUE5_5()
        {
            TestSubsection("BlankGame", TestFolder, "TestUE5_5", EngineVersion.VER_UE5_5, new Usmap(Path.Combine(TestFolder, "TestUE5_5", "BlankGame", "BlankUE5_5.usmap")));
        }

        /// <summary>
        /// In this test, we test several traditional assets specifically from Unreal Engine 5.6 games.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestTraditionalUE5_6()
        {
            TestSubsection("BpThirdPerson", TestFolder, "TestUE5_6", EngineVersion.VER_UE5_6, new Usmap(Path.Combine(TestFolder, "TestUE5_6", "BpThirdPerson", "ExplicitEnumValuesExample.usmap")));
            TestSubsection("Grounded2", TestFolder, "TestUE5_6", EngineVersion.VER_UE5_6, new Usmap(Path.Combine(TestFolder, "TestUE5_6", "Grounded2", "Mappings.usmap")));
        }

        /// <summary>
        /// In this test, we test several traditional assets specifically from Unreal Engine 5.7 games.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestTraditionalUE5_7()
        {
            TestSubsection("NanosWorld", TestFolder, "TestUE5_7", EngineVersion.VER_UE5_7, new Usmap(Path.Combine(TestFolder, "TestUE5_7", "NanosWorld", "NanosWorld.usmap")));
            TestSubsection("FarFarWest", TestFolder, "TestUE5_7", EngineVersion.VER_UE5_7, new Usmap(Path.Combine(TestFolder, "TestUE5_7", "FarFarWest", "FarFarWest.usmap")));
            TestSubsection("Grounded2", TestFolder, "TestUE5_7", EngineVersion.VER_UE5_7, new Usmap(Path.Combine(TestFolder, "TestUE5_7", "Grounded2", "Grounded2_0.6.0.usmap")));
        }

        /// <summary>
        /// In this test, we test several traditional assets specifically from Unreal Engine 5.8 games.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestTraditionalUE5_8()
        {
            TestSubsection("Noro", TestFolder, "TestUE5_8", EngineVersion.VER_UE5_8, new Usmap(Path.Combine(TestFolder, "TestUE5_8", "Noro", "Noro-Shipping.usmap")));
        }

        /// <summary>
        /// In this test, we test several editor assets specifically from Unreal Engine 5.7 games.
        /// Binary equality is expected.
        /// </summary>
        [TestMethod]
        public void TestEditorUE5_7()
        {
            TestSubsection("Blueprints", TestFolder, "TestEditorUE5_7", EngineVersion.VER_UE5_7);
        }

        /// <summary>
        /// In this test, we test the Clone function, along with indexers for assets and exports.
        /// </summary>
        [TestMethod]
        public void TestClone()
        {
            var mappings = new Usmap(Path.Combine(TestFolder, "TestUE5_3", "RON", "ReadyOrNot.usmap"));

            // clone everything and check for binary equality
            var blueprint = new UAsset(Path.Combine(TestFolder, "TestUE5_3", "RON", "AmmoDataTable.uasset"), EngineVersion.VER_UE5_3, mappings);
            for (int i = 0; i < blueprint.Exports.Count; i++)
            {
                Export curExp = blueprint.Exports[i];
                if (curExp is NormalExport nExp)
                {
                    for (int j = 0; j < nExp.Data.Count; j++)
                    {
                        nExp.Data[j] = (PropertyData)nExp.Data[j].Clone();
                    }
                }
                if (curExp is DataTableExport dtExp)
                {
                    for (int j = 0; j < dtExp.Table.Data.Count; j++)
                    {
                        dtExp.Table.Data[j] = (StructPropertyData)dtExp.Table.Data[j].Clone();
                    }
                }
            }
            Assert.IsTrue(blueprint.VerifyBinaryEquality());

            // some basic tests with the indexers
            DataTableExport exp = (DataTableExport)blueprint["AmmoDataTable"];
            StructPropertyData struc = (StructPropertyData)exp["556x45JHP"];
            StructPropertyData nuevo = (StructPropertyData)struc.Clone();
            nuevo["Damage"] = new FloatPropertyData() { Value = 60 };
            exp["556x45JHP_MODIFIED"] = nuevo;

            // save, read again, and verify
            blueprint.Write(blueprint.FilePath);

            var blueprint2 = new UAsset(blueprint.FilePath, EngineVersion.VER_UE5_3, mappings);
            Assert.IsTrue(blueprint2.VerifyBinaryEquality());

            DataTableExport exp2 = (DataTableExport)blueprint["AmmoDataTable"];
            StructPropertyData struc2 = (StructPropertyData)exp["556x45JHP"];
            StructPropertyData struc2_2 = (StructPropertyData)exp["556x45JHP_MODIFIED"];
            Assert.IsTrue(struc2["Damage"] is FloatPropertyData blah2 && blah2.Value == 30);
            Assert.IsTrue(struc2_2["Damage"] is FloatPropertyData blah3 && blah3.Value == 60);
        }

        /// <summary>
        /// In this test, we save and load a .pak file to verify functionality of the repak interop.
        /// </summary>
        [TestMethod]
        public void TestRepak()
        {
            Console.WriteLine("Writing pak");
            using (FileStream stream = new FileStream("output2.pak", FileMode.Create))
            {
                var builder = new PakBuilder();
                var pak_writer = builder.Writer(stream);
                pak_writer.WriteFile("a_file.txt", Encoding.ASCII.GetBytes("some file contents\n"));
                pak_writer.WriteFile("another_file.txt", Encoding.ASCII.GetBytes("lorem ipsum\ndolor sit\n"));
                pak_writer.WriteFile("nested/file.txt", Encoding.ASCII.GetBytes("hello world\n"));
                pak_writer.WriteIndex();
            }
            Console.WriteLine("Reading pak");
            using (FileStream stream = new FileStream("output2.pak", FileMode.Open))
            {
                var builder = new PakBuilder();
                var pak_reader = builder.Reader(stream);
                foreach (var file in pak_reader.Files())
                {
                    Console.WriteLine($"File: {file}");
                    var bytes = pak_reader.Get(stream, file);
                    Console.WriteLine($"Contents: {Encoding.ASCII.GetString(bytes)}");
                }
            }
        }

        /// <summary>
        /// In this test, we parse a .usmap containing an OptionalProperty (as currently produced by Dumper-7) to verify compatibility.
        /// </summary>
        [TestMethod]
        public void TestUsmapWithOptionalProperty()
        {
            var usmap = new Usmap(Path.Combine(TestFolder, "TestUE5_4", "BlankGame", "BlankGame_Dumper-7.usmap"));
            Assert.AreEqual(31948, usmap.NameMap.Count);
            Assert.AreEqual(1565, usmap.EnumMap.Count);
            Assert.AreEqual(7657, usmap.Schemas.Count);
        }

        /// <summary>
        /// In this test, we parse a .usmap with explicit enum values.
        /// </summary>
        [TestMethod]
        public void TestUsmapWithExplicitEnumValues()
        {
            var usmap = new Usmap(Path.Combine(TestFolder, "TestUE5_6", "BpThirdPerson", "ExplicitEnumValuesExample.usmap"));
            Assert.AreEqual(36767, usmap.NameMap.Count);
            Assert.AreEqual(1739, usmap.EnumMap.Count);
            Assert.AreEqual(9230, usmap.Schemas.Count);
        }

        /// <summary>
        /// In this test, we do tests for various underlying enum types within a DataTable row to ensure that it parses correctly and maintains binary equality.
        /// </summary>
        [TestMethod]
        public void TestUnderlyingEnumTypes()
        {
            var usmap = new Usmap(Path.Combine(TestFolder, "TestUE5_1", "UnderlyingEnumTypes", "UnderlyingEnumTypes.usmap"));
            var assetPath = Path.Combine(TestFolder, "TestUE5_1", "UnderlyingEnumTypes", "NewDataTable.uasset");
            var tester = new UAsset(assetPath, EngineVersion.VER_UE5_1, usmap);
            Assert.IsTrue(tester.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester);
            Assert.IsTrue(tester.Exports.Count == 1);

            var ourDataTableExport = tester.Exports[0] as DataTableExport;
            var ourTable = ourDataTableExport?.Table;
            Assert.IsNotNull(ourTable);

            // Check out the first entry to make sure it's parsing alright
            StructPropertyData firstEntry = ourTable.Data[1];
            for (int i = 0; i < firstEntry.Value.Count; i++)
            {
                var propData = firstEntry.Value[i];
                if (propData is EnumPropertyData enumProp && enumProp.InnerType?.Value?.Value != "Int64Property") enumProp.Value = FName.DefineDummy(tester, "Two");
                if (propData is EnumPropertyData enumProp64 && enumProp64.InnerType?.Value?.Value == "Int64Property") enumProp64.Value = FName.DefineDummy(tester, "None");
            }

            // Save the modified table
            tester.Write(Path.Combine(TestFolder, "MODIFIED.uasset"));

            // Load the modified table back in and make sure we're good
            var tester2 = new UAsset(Path.Combine(TestFolder, "MODIFIED.uasset"), EngineVersion.VER_UE5_1, usmap);
            Assert.IsTrue(tester2.VerifyBinaryEquality());
            AssertAllExportsParsedCorrectly(tester2);
            Assert.IsTrue(tester2.Exports.Count == 1);

            firstEntry = (tester2.Exports[0] as DataTableExport)?.Table?.Data?[1];
            Assert.IsNotNull(firstEntry);
            Console.WriteLine($"{"#",-2} {"Name",-20} {"Type",-15} {"Sub Type",-15} {"Value",-10} Offset");
            Console.WriteLine("-------------------------------------------------------------------------");
            for (int i = 0; i < firstEntry.Value.Count; i++)
            {
                var propData = firstEntry.Value[i];
                if (propData is EnumPropertyData enumProp)
                {
                    Console.WriteLine($"{i}: {propData.Name,-20} {propData.PropertyType,-15} {enumProp.InnerType?.Value?.Value,-15} {propData.RawValue,-10} {propData.Offset}");
                }
                else
                {
                    Console.WriteLine($"{i}: {propData.Name,-20} {propData.PropertyType,-15} {"None",-15} {propData.RawValue,-10} {propData.Offset}");
                }
            }

            // Save and check that it's binary equal to what we originally had
            tester2.Write(tester2.FilePath);
            Assert.IsTrue(File.ReadAllBytes(assetPath).SequenceEqual(File.ReadAllBytes(Path.Combine(TestFolder, "MODIFIED.uasset"))));
        }

        public static MemoryStream PathToStream(string p)
        {
            using (FileStream origStream = File.Open(p, FileMode.Open, new FileInfo(p).IsReadOnly ? FileAccess.Read : FileAccess.ReadWrite))
            {
                MemoryStream completeStream = new MemoryStream();
                origStream.CopyTo(completeStream);

                try
                {
                    var targetFile = Path.ChangeExtension(p, "uexp");
                    if (File.Exists(targetFile))
                    {
                        using (FileStream newStream = File.Open(targetFile, FileMode.Open))
                        {
                            completeStream.Seek(0, SeekOrigin.End);
                            newStream.CopyTo(completeStream);
                        }
                    }
                }
                catch (FileNotFoundException) { }

                completeStream.Seek(0, SeekOrigin.Begin);
                return completeStream;
            }
        }

#if DEBUGTRACING
        [TestMethod]
        public void TestTracing()
        {
            Console.WriteLine("asdf");

            var stream = new UAssetAPI.Trace.TraceStream(PathToStream(Path.Combine(TestFolder, "TestMaterials", "M_COM_DetailMaster_B.uasset")));

            // Verify the files can be parsed

            Trace.LoggingAspect.Start(stream);
            var tester = new UAsset(new AssetBinaryReader(stream), EngineVersion.VER_UE4_18);
            Trace.LoggingAspect.Stop();

            //Assert.IsTrue(tester.VerifyBinaryEquality());
            //CheckAllExportsParsedCorrectly(tester);
        }
#endif

        [AssemblyCleanup()]
        public static void AssemblyCleanup()
        {
            foreach (var path in Directory.GetDirectories("."))
            {
                if (Path.GetFileName(path).Length < 4 || Path.GetFileName(path).Substring(0, 4).ToLowerInvariant() != "test") continue;
                try
                {
                    Directory.Delete(path, true);
                }
                catch { }
            }
        }
    }
}
