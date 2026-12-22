using Core.Data.SqlClient.Server;
using System.Diagnostics;

namespace Core.Data.SqlClient.Parser
{
    internal class TdsParameterSetter : SmiTypedGetterSetter
    {
        #region Private fields

        private TdsRecordBufferSetter _target;

        #endregion

        #region ctor & control

        internal TdsParameterSetter(TdsParserStateObject stateObj, SmiMetaData md)
        {
            _target = new TdsRecordBufferSetter(stateObj, md);
        }

        #endregion

        #region TypedGetterSetter overrides

        /// <summary>
        /// Are calls to Get methods allowed?
        /// </summary>
        protected override bool CanGet => false;

        /// <summary>
        /// Are calls to Set methods allowed?
        /// </summary>
        protected override bool CanSet => true;

        // valid for structured types
        //  This method called for both get and set.
        internal override SmiTypedGetterSetter GetTypedGetterSetter(int ordinal)
        {
            Debug.Assert(0 == ordinal, "TdsParameterSetter only supports 0 for ordinal.  Actual = " + ordinal);
            return _target;
        }

        // Set value to null
        //  valid for all types
        public override void SetDBNull(int ordinal)
        {
            Debug.Assert(0 == ordinal, "TdsParameterSetter only supports 0 for ordinal.  Actual = " + ordinal);
            _target.EndElements();
        }
        #endregion
    }
}
