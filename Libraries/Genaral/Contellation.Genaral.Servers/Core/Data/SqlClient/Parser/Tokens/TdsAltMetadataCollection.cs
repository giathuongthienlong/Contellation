namespace Core.Data.SqlClient.Parser.Tokens
{
    internal sealed class TdsAltMetadataCollection
    {
        private readonly List<TdsColumnMetadataToken> _altMetadataSetArray;

        internal TdsAltMetadataCollection()
        {
            _altMetadataSetArray = new List<TdsColumnMetadataToken>();
        }

        internal TdsColumnMetadataToken MetadataSet { get; set; }

        public object Clone()
        {
            TdsAltMetadataCollection result = new() { MetadataSet = MetadataSet?.Clone() };

            foreach (TdsColumnMetadataToken set in _altMetadataSetArray)
            {
                result._altMetadataSetArray.Add(set.Clone());
            }

            return result;
        }

        internal TdsColumnMetadataToken GetAltMetadata(int id)
        {
            foreach (TdsColumnMetadataToken altMetaDataSet in _altMetadataSetArray)
            {
                if (altMetaDataSet.id == id)
                {
                    return altMetaDataSet;
                }
            }

            return null;
        }

        internal void SetAltMetadata(TdsColumnMetadataToken altMetadataSet)
        {
            int newId = altMetadataSet.id;
            for (int i = 0; i < _altMetadataSetArray.Count; i++)
            {
                if (_altMetadataSetArray[i].id == newId)
                {
                    _altMetadataSetArray[i] = altMetadataSet;
                    return;
                }
            }

            _altMetadataSetArray.Add(altMetadataSet);
        }
    }
}
