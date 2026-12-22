using Core.Data.Common;
using Core.Data.Common.ConnectionString;
using Core.Data.SqlClient;
using System.Data;
using System.Diagnostics;
using System.Text;

namespace Contellation.Genaral.Servers.Data.Common
{
    [Serializable]
    internal sealed class DbConnectionString
    {
        readonly private string _encryptedUsersConnectionString;

        readonly private Dictionary<string, string> _parsetable;

        readonly private NameValuePair _keychain;

        readonly private bool _hasPassword;

        readonly private string[] _restrictionValues;
        readonly private string _restrictions;

        readonly private KeyRestrictionBehavior _behavior;

#pragma warning disable 169
        readonly private string _encryptedActualConnectionString;
#pragma warning restore 169

        internal DbConnectionString(
            string value,
            string restrictions,
            KeyRestrictionBehavior behavior,
            IReadOnlyDictionary<string, string> synonyms)
            : this(new SqlConnectionOptions(value), restrictions, behavior, synonyms, false)
        {
        }

        internal DbConnectionString(SqlConnectionOptions connectionOptions)
            : this(connectionOptions, (string)null, KeyRestrictionBehavior.AllowOnly, null, true)
        {
        }

        private DbConnectionString(
            SqlConnectionOptions connectionOptions,
            string restrictions,
            KeyRestrictionBehavior behavior,
            IReadOnlyDictionary<string, string> synonyms,
            bool mustCloneDictionary)
        {
            // used by DBDataPermission
            Debug.Assert(connectionOptions != null, "null connectionOptions");
            switch (behavior)
            {
                case KeyRestrictionBehavior.PreventUsage:
                case KeyRestrictionBehavior.AllowOnly:
                    _behavior = behavior;
                    break;
                default:
                    throw ADP.InvalidKeyRestrictionBehavior(behavior);
            }

            _encryptedUsersConnectionString = connectionOptions.UsersConnectionString(false);
            _hasPassword = connectionOptions._hasPasswordKeyword;
            _parsetable = connectionOptions.Parsetable;
            _keychain = connectionOptions._keyChain;

            if (_hasPassword && !connectionOptions.HasPersistablePassword)
            {

                if (mustCloneDictionary)
                {
                    _parsetable = new Dictionary<string, string>(_parsetable, _parsetable.Comparer);
                }

                const string star = "*";
                if (_parsetable.ContainsKey(DbConnectionStringKeywords.Password))
                {
                    _parsetable[DbConnectionStringKeywords.Password] = star;
                }
                if (_parsetable.ContainsKey(DbConnectionStringSynonyms.Pwd))
                {
                    _parsetable[DbConnectionStringSynonyms.Pwd] = star;
                }

                _keychain = connectionOptions.ReplacePasswordPwd(out _encryptedUsersConnectionString, true);
            }

            if (!string.IsNullOrEmpty(restrictions))
            {
                _restrictionValues = ParseRestrictions(restrictions, synonyms);
                _restrictions = restrictions;
            }
        }

        private DbConnectionString(
            DbConnectionString connectionString,
            string[] restrictionValues,
            KeyRestrictionBehavior behavior)
        {
            _encryptedUsersConnectionString = connectionString._encryptedUsersConnectionString;
            _parsetable = connectionString._parsetable;
            _keychain = connectionString._keychain;
            _hasPassword = connectionString._hasPassword;

            _restrictionValues = restrictionValues;
            _restrictions = null;
            _behavior = behavior;

            Verify(restrictionValues);
        }

        internal KeyRestrictionBehavior Behavior
        {
            get { return _behavior; }
        }

        internal string ConnectionString
        {
            get { return _encryptedUsersConnectionString; }
        }

        internal bool IsEmpty
        {
            get { return _keychain == null; }
        }

        internal NameValuePair KeyChain
        {
            get { return _keychain; }
        }

        internal string Restrictions
        {
            get
            {
                string restrictions = _restrictions;
                if (restrictions == null)
                {
                    string[] restrictionValues = _restrictionValues;
                    if (restrictionValues != null && (0 < restrictionValues.Length))
                    {
                        StringBuilder builder = new StringBuilder();
                        for (int i = 0; i < restrictionValues.Length; ++i)
                        {
                            if (!string.IsNullOrEmpty(restrictionValues[i]))
                            {
                                builder.Append(restrictionValues[i]);
                                builder.Append("=;");
                            }
#if DEBUG
                            else
                            {
                                Debug.Assert(false, "empty restriction");
                            }
#endif
                        }
                        restrictions = builder.ToString();
                    }
                }
                return (restrictions != null ? restrictions : "");
            }
        }

        internal string this[string keyword]
        {
            get { return (string)_parsetable[keyword]; }
        }

        internal bool ContainsKey(string keyword)
        {
            return _parsetable.ContainsKey(keyword);
        }

        internal DbConnectionString Intersect(DbConnectionString entry)
        {
            KeyRestrictionBehavior behavior = _behavior;
            string[] restrictionValues = null;

            if (entry == null)
            {
                behavior = KeyRestrictionBehavior.AllowOnly;
            }
            else if (this._behavior != entry._behavior)
            {
                behavior = KeyRestrictionBehavior.AllowOnly;

                if (KeyRestrictionBehavior.AllowOnly == entry._behavior)
                {
                    if (!ADP.IsEmptyArray(_restrictionValues))
                    {
                        if (!ADP.IsEmptyArray(entry._restrictionValues))
                        {
                            restrictionValues = NewRestrictionAllowOnly(entry._restrictionValues, _restrictionValues);
                        }
                        else
                        {
                        }
                    }
                    else
                    {
                        restrictionValues = entry._restrictionValues;
                    }
                }
                else if (!ADP.IsEmptyArray(_restrictionValues))
                {
                    if (!ADP.IsEmptyArray(entry._restrictionValues))
                    {
                        restrictionValues = NewRestrictionAllowOnly(_restrictionValues, entry._restrictionValues);
                    }
                    else
                    {
                        restrictionValues = _restrictionValues;
                    }
                }
                else
                {
                }
            }
            else if (KeyRestrictionBehavior.PreventUsage == this._behavior)
            {
                if (ADP.IsEmptyArray(_restrictionValues))
                {
                    restrictionValues = entry._restrictionValues;
                }
                else if (ADP.IsEmptyArray(entry._restrictionValues))
                {
                    restrictionValues = _restrictionValues;
                }
                else
                {
                    restrictionValues = NoDuplicateUnion(_restrictionValues, entry._restrictionValues);
                }
            }
            else if (!ADP.IsEmptyArray(_restrictionValues) && !ADP.IsEmptyArray(entry._restrictionValues))
            {
                if (this._restrictionValues.Length <= entry._restrictionValues.Length)
                {
                    restrictionValues = NewRestrictionIntersect(_restrictionValues, entry._restrictionValues);
                }
                else
                {
                    restrictionValues = NewRestrictionIntersect(entry._restrictionValues, _restrictionValues);
                }
            }
            else
            {
            }

            Debug.Assert(!_hasPassword || ContainsKey(DbConnectionStringKeywords.Password) || ContainsKey(DbConnectionStringSynonyms.Pwd), "OnDeserialized password mismatch this");
            Debug.Assert(entry == null || !entry._hasPassword || entry.ContainsKey(DbConnectionStringKeywords.Password) || entry.ContainsKey(DbConnectionStringSynonyms.Pwd), "OnDeserialized password mismatch entry");

            DbConnectionString value = new DbConnectionString(this, restrictionValues, behavior);
            ValidateCombinedSet(this, value);
            ValidateCombinedSet(entry, value);

            return value;
        }

        [Conditional("DEBUG")]
        private void ValidateCombinedSet(DbConnectionString componentSet, DbConnectionString combinedSet)
        {
            Debug.Assert(combinedSet != null, "The combined connection string should not be null");
            if ((componentSet != null) && (combinedSet._restrictionValues != null) && (componentSet._restrictionValues != null))
            {
                if (componentSet._behavior == KeyRestrictionBehavior.AllowOnly)
                {
                    if (combinedSet._behavior == KeyRestrictionBehavior.AllowOnly)
                    {
#if DEBUG
                        HashSet<string> combined = new HashSet<string>(combinedSet._restrictionValues);
                        HashSet<string> component = new HashSet<string>(componentSet._restrictionValues);
                        combined.ExceptWith(component);
                        Debug.Assert(combined.Count == 0, "Combined set allows values not allowed by component set");
#endif
                    }
                    else if (combinedSet._behavior == KeyRestrictionBehavior.PreventUsage)
                    {
                    }
                    else
                    {
                        Debug.Assert(false, string.Format("Unknown behavior for combined set: {0}", combinedSet._behavior));
                    }
                }
                else if (componentSet._behavior == KeyRestrictionBehavior.PreventUsage)
                {
                    if (combinedSet._behavior == KeyRestrictionBehavior.AllowOnly)
                    {
#if DEBUG
                        HashSet<string> combined = new HashSet<string>(combinedSet._restrictionValues);
                        HashSet<string> component = new HashSet<string>(componentSet._restrictionValues);
                        combined.IntersectWith(component);
                        Debug.Assert(combined.Count == 0, "Combined values allows values prevented by component set");
#endif
                    }
                    else if (combinedSet._behavior == KeyRestrictionBehavior.PreventUsage)
                    {
#if DEBUG
                        HashSet<string> combined = new HashSet<string>(combinedSet._restrictionValues);
                        HashSet<string> component = new HashSet<string>(componentSet._restrictionValues);
                        component.IntersectWith(combined);
                        Debug.Assert(component.Count == 0, "Combined values does not prevent all of the values prevented by the component set");
#endif
                    }
                    else
                    {
                        Debug.Assert(false, string.Format("Unknown behavior for combined set: {0}", combinedSet._behavior));
                    }
                }
                else
                {
                    Debug.Assert(false, string.Format("Unknown behavior for component set: {0}", componentSet._behavior));
                }
            }
        }

        private bool IsRestrictedKeyword(string key)
        {
            return (_restrictionValues == null || (0 > Array.BinarySearch(_restrictionValues, key, StringComparer.Ordinal)));
        }

        internal bool IsSupersetOf(DbConnectionString entry)
        {
            Debug.Assert(!_hasPassword || ContainsKey(DbConnectionStringKeywords.Password) || ContainsKey(DbConnectionStringSynonyms.Pwd), "OnDeserialized password mismatch this");
            Debug.Assert(!entry._hasPassword || entry.ContainsKey(DbConnectionStringKeywords.Password) || entry.ContainsKey(DbConnectionStringSynonyms.Pwd), "OnDeserialized password mismatch entry");

            switch (_behavior)
            {
                case KeyRestrictionBehavior.AllowOnly:
                    for (NameValuePair current = entry.KeyChain; current != null; current = current.Next)
                    {
                        if (!ContainsKey(current.Name) && IsRestrictedKeyword(current.Name))
                        {
                            return false;
                        }
                    }
                    break;
                case KeyRestrictionBehavior.PreventUsage:
                    if (_restrictionValues != null)
                    {
                        foreach (string restriction in _restrictionValues)
                        {
                            if (entry.ContainsKey(restriction))
                            {
                                return false;
                            }
                        }
                    }
                    break;
                default:
                    Debug.Assert(false, "invalid KeyRestrictionBehavior");
                    throw ADP.InvalidKeyRestrictionBehavior(_behavior);
            }
            return true;
        }

        static private string[] NewRestrictionAllowOnly(string[] allowonly, string[] preventusage)
        {
            List<string> newlist = null;
            for (int i = 0; i < allowonly.Length; ++i)
            {
                if (0 > Array.BinarySearch(preventusage, allowonly[i], StringComparer.Ordinal))
                {
                    if (newlist == null)
                    {
                        newlist = new List<string>();
                    }
                    newlist.Add(allowonly[i]);
                }
            }
            string[] restrictionValues = null;
            if (newlist != null)
            {
                restrictionValues = newlist.ToArray();
            }
            Verify(restrictionValues);
            return restrictionValues;
        }

        static private string[] NewRestrictionIntersect(string[] a, string[] b)
        {
            List<string> newlist = null;
            for (int i = 0; i < a.Length; ++i)
            {
                if (0 <= Array.BinarySearch(b, a[i], StringComparer.Ordinal))
                {
                    if (newlist == null)
                    {
                        newlist = new List<string>();
                    }
                    newlist.Add(a[i]);
                }
            }
            string[] restrictionValues = null;
            if (newlist != null)
            {
                restrictionValues = newlist.ToArray();
            }
            Verify(restrictionValues);
            return restrictionValues;
        }

        static private string[] NoDuplicateUnion(string[] a, string[] b)
        {
#if DEBUG
            Debug.Assert(a != null && 0 < a.Length, "empty a");
            Debug.Assert(b != null && 0 < b.Length, "empty b");
            Verify(a);
            Verify(b);
#endif
            List<string> newlist = new List<string>(a.Length + b.Length);
            for (int i = 0; i < a.Length; ++i)
            {
                newlist.Add(a[i]);
            }
            for (int i = 0; i < b.Length; ++i)
            { // find duplicates
                if (0 > Array.BinarySearch(a, b[i], StringComparer.Ordinal))
                {
                    newlist.Add(b[i]);
                }
            }
            string[] restrictionValues = newlist.ToArray();
            Array.Sort(restrictionValues, StringComparer.Ordinal);
            Verify(restrictionValues);
            return restrictionValues;
        }

        private static string[] ParseRestrictions(string restrictions, IReadOnlyDictionary<string, string> synonyms)
        {
#if DEBUG
            SqlClientEventSource.Log.TryAdvancedTraceEvent("<comm.DbConnectionString|INFO|ADV> Restrictions='{0}'", restrictions);
#endif
            List<string> restrictionValues = new List<string>();
            StringBuilder buffer = new StringBuilder(restrictions.Length);

            int nextStartPosition = 0;
            int endPosition = restrictions.Length;
            while (nextStartPosition < endPosition)
            {
                int startPosition = nextStartPosition;

                string keyname;
                nextStartPosition = SqlConnectionOptions.GetKeyValuePair(restrictions, startPosition, buffer, out keyname, out _);
                if (!string.IsNullOrEmpty(keyname))
                {
#if DEBUG
                    SqlClientEventSource.Log.TryAdvancedTraceEvent("<comm.DbConnectionString|INFO|ADV> KeyName='{0}'", keyname);
#endif
                    string realkeyname = synonyms != null ? (string)synonyms[keyname] : keyname; // MDAC 85144
                    if (string.IsNullOrEmpty(realkeyname))
                    {
                        throw ADP.KeywordNotSupported(keyname);
                    }
                    restrictionValues.Add(realkeyname);
                }
            }
            return RemoveDuplicates(restrictionValues.ToArray());

        }

        static internal string[] RemoveDuplicates(string[] restrictions)
        {
            int count = restrictions.Length;
            if (0 < count)
            {
                Array.Sort(restrictions, StringComparer.Ordinal);

                for (int i = 1; i < restrictions.Length; ++i)
                {
                    string prev = restrictions[i - 1];
                    if ((0 == prev.Length) || (prev == restrictions[i]))
                    {
                        restrictions[i - 1] = null;
                        count--;
                    }
                }
                if (0 == restrictions[restrictions.Length - 1].Length)
                {
                    restrictions[restrictions.Length - 1] = null;
                    count--;
                }
                if (count != restrictions.Length)
                {
                    string[] tmp = new String[count];
                    count = 0;
                    for (int i = 0; i < restrictions.Length; ++i)
                    {
                        if (restrictions[i] != null)
                        {
                            tmp[count++] = restrictions[i];
                        }
                    }
                    restrictions = tmp;
                }
            }
            Verify(restrictions);
            return restrictions;
        }

        [Conditional("DEBUG")]
        private static void Verify(string[] restrictionValues)
        {
            if (restrictionValues != null)
            {
                for (int i = 1; i < restrictionValues.Length; ++i)
                {
                    Debug.Assert(!string.IsNullOrEmpty(restrictionValues[i - 1]), "empty restriction");
                    Debug.Assert(!string.IsNullOrEmpty(restrictionValues[i]), "empty restriction");
                    Debug.Assert(0 >= StringComparer.Ordinal.Compare(restrictionValues[i - 1], restrictionValues[i]));
                }
            }
        }
    }
}
