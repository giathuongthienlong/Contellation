using Contellation.Genaral.Enums.QRCoder;

namespace Contellation.Genaral.Structs.QRCoder
{
    internal struct ECCInfo
    {
        public ECCInfo(int version, ECCLevel errorCorrectionLevel, int totalDataCodewords,
            int eccPerBlock, int blocksInGroup1, int codewordsInGroup1, int blocksInGroup2, int codewordsInGroup2)
        {
            Version = version;
            ErrorCorrectionLevel = errorCorrectionLevel;
            TotalDataCodewords = totalDataCodewords;
            TotalDataBits = totalDataCodewords * 8;
            ECCPerBlock = eccPerBlock;
            BlocksInGroup1 = blocksInGroup1;
            CodewordsInGroup1 = codewordsInGroup1;
            BlocksInGroup2 = blocksInGroup2;
            CodewordsInGroup2 = codewordsInGroup2;
        }

        public ECCInfo(int version, ECCLevel errorCorrectionLevel, int totalDataCodewords, int totalDataBits, int eccPerBlock)
        {
            Version = version;
            ErrorCorrectionLevel = errorCorrectionLevel;
            TotalDataCodewords = totalDataCodewords;
            TotalDataBits = totalDataBits;
            ECCPerBlock = eccPerBlock;
            BlocksInGroup1 = 1;
            CodewordsInGroup1 = totalDataCodewords;
            BlocksInGroup2 = 0;
            CodewordsInGroup2 = 0;
        }

        /// <summary>
        /// Gets the version number of the QR code.
        /// </summary>
        public int Version { get; }

        /// <summary>
        /// Gets the error correction level of the QR code.
        /// </summary>
        public ECCLevel ErrorCorrectionLevel { get; }

        /// <summary>
        /// Gets the total number of data codewords for this version and error correction level.
        /// </summary>
        public int TotalDataCodewords { get; }

        /// <summary>
        /// Gets the total number of data codewords for this version and error correction level.
        /// </summary>
        public int TotalDataBits { get; }

        /// <summary>
        /// Gets the number of error correction codewords per block.
        /// </summary>
        public int ECCPerBlock { get; }

        /// <summary>
        /// Gets the number of blocks in group 1.
        /// </summary>
        public int BlocksInGroup1 { get; }

        /// <summary>
        /// Gets the number of codewords in each block of group 1.
        /// </summary>
        public int CodewordsInGroup1 { get; }

        /// <summary>
        /// Gets the number of blocks in group 2, if any.
        /// </summary>
        public int BlocksInGroup2 { get; }

        /// <summary>
        /// Gets the number of codewords in each block of group 2, if any.
        /// </summary>
        public int CodewordsInGroup2 { get; }
    }
}
