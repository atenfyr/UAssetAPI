using System;
using UAssetAPI.UnrealTypes;
using UAssetAPI.ExportTypes;

namespace UAssetAPI.Kismet.Bytecode.Expressions
{
    /// <summary>
    /// A single Kismet bytecode instruction, corresponding to the <see cref="EExprToken.EX_TextConst"/> instruction.
    /// </summary>
    public class EX_TextConst : KismetExpression<FScriptText>
    {
        /// <summary>
        /// The token of this expression.
        /// </summary>
        public override EExprToken Token { get { return EExprToken.EX_TextConst; } }

        public EX_TextConst()
        {

        }

        /// <summary>
        /// Reads out the expression from a BinaryReader.
        /// </summary>
        /// <param name="reader">The BinaryReader to read from.</param>
        public override void Read(AssetBinaryReader reader)
        {
            Value = new FScriptText();
            Value.Read(reader);
        }

        /// <summary>
        /// Writes the expression to a BinaryWriter.
        /// </summary>
        /// <param name="writer">The BinaryWriter to write from.</param>
        /// <returns>The iCode offset of the data that was written.</returns>
        public override int Write(AssetBinaryWriter writer)
        {
            return Value.Write(writer);
        }

        public override void Visit(UAsset asset, ref uint offset, Action<KismetExpression, uint> visitor)
        {
            base.Visit(asset, ref offset, visitor);
            offset += 1; // TextLiteralType
            switch (Value.TextLiteralType)
            {
                case EBlueprintTextLiteralType.Empty:
                    break;
                case EBlueprintTextLiteralType.LocalizedText:
                case EBlueprintTextLiteralType.LocalizedTextWithNotes:
                    Value.LocalizedSource.Visit(asset, ref offset, visitor);
                    Value.LocalizedKey.Visit(asset, ref offset, visitor);
                    Value.LocalizedNamespace.Visit(asset, ref offset, visitor);
                    if (Value.TextLiteralType == EBlueprintTextLiteralType.LocalizedTextWithNotes) Value.LocalizedDevNotes.Visit(asset, ref offset, visitor);
                    break;
                case EBlueprintTextLiteralType.InvariantText:
                    Value.InvariantLiteralString.Visit(asset, ref offset, visitor);
                    break;
                case EBlueprintTextLiteralType.LiteralString:
                    Value.LiteralString.Visit(asset, ref offset, visitor);
                    break;
                case EBlueprintTextLiteralType.StringTableEntry:
                    offset += 8; // StringTableAsset
                    Value.StringTableId.Visit(asset, ref offset, visitor);
                    Value.StringTableKey.Visit(asset, ref offset, visitor);
                    break;
            }
        }
    }
}
