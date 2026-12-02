using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Core
{
    /// <summary>
    /// Reads and writes snapshot data in a per-snapshot SQLite file.
    /// </summary>
    public sealed class SnapshotStore
    {
        private static bool _sqliteInitialized;
        private readonly string _filePath;

        /// <summary>
        /// Creates a store bound to the given SQLite file path.
        /// </summary>
        public SnapshotStore(string filePath)
        {
            _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
            InitSqlite();
        }

        /// <summary>
        /// Initializes the SQLite native library once per process.
        /// </summary>
        public static void InitSqlite()
        {
            if (_sqliteInitialized) return;
            SQLitePCL.Batteries_V2.Init();
            _sqliteInitialized = true;
        }

        /// <summary>
        /// Creates a new snapshot file with metadata and element records.
        /// </summary>
        public void CreateSnapshot(Dictionary<string, string> meta, IEnumerable<SnapshotRecord> records)
        {
            string dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            using var conn = Open(writable: true);

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    CREATE TABLE snapshot_meta (
                        key   TEXT PRIMARY KEY,
                        value TEXT
                    );
                    CREATE TABLE elements (
                        unique_id     TEXT PRIMARY KEY,
                        element_id    INTEGER,
                        category      TEXT,
                        element_class TEXT,
                        type_name     TEXT,
                        type_id       INTEGER,
                        view_id       INTEGER,
                        sheet_number  TEXT,
                        view_name     TEXT,
                        hash          TEXT,
                        data_json     TEXT
                    );
                    CREATE TABLE acceptances (
                        id           INTEGER PRIMARY KEY AUTOINCREMENT,
                        unique_id    TEXT,
                        parameter    TEXT,
                        accepted_by  TEXT,
                        accepted_at  TEXT,
                        note         TEXT,
                        compare_hash TEXT
                    );";
                cmd.ExecuteNonQuery();
            }

            using var tx = conn.BeginTransaction();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO snapshot_meta (key, value) VALUES ($k, $v)";
                var pK = cmd.Parameters.Add("$k", SqliteType.Text);
                var pV = cmd.Parameters.Add("$v", SqliteType.Text);
                foreach (var kv in meta)
                {
                    pK.Value = kv.Key;
                    pV.Value = (object)kv.Value ?? DBNull.Value;
                    cmd.ExecuteNonQuery();
                }
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"INSERT INTO elements
                    (unique_id, element_id, category, element_class, type_name, type_id,
                     view_id, sheet_number, view_name, hash, data_json)
                    VALUES ($uid, $eid, $cat, $cls, $tn, $tid, $vid, $sn, $vn, $h, $dj)";

                var pUid = cmd.Parameters.Add("$uid", SqliteType.Text);
                var pEid = cmd.Parameters.Add("$eid", SqliteType.Integer);
                var pCat = cmd.Parameters.Add("$cat", SqliteType.Text);
                var pCls = cmd.Parameters.Add("$cls", SqliteType.Text);
                var pTn  = cmd.Parameters.Add("$tn",  SqliteType.Text);
                var pTid = cmd.Parameters.Add("$tid", SqliteType.Integer);
                var pVid = cmd.Parameters.Add("$vid", SqliteType.Integer);
                var pSn  = cmd.Parameters.Add("$sn",  SqliteType.Text);
                var pVn  = cmd.Parameters.Add("$vn",  SqliteType.Text);
                var pH   = cmd.Parameters.Add("$h",   SqliteType.Text);
                var pDj  = cmd.Parameters.Add("$dj",  SqliteType.Text);

                foreach (var r in records)
                {
                    pUid.Value = r.UniqueId;
                    pEid.Value = r.ElementId;
                    pCat.Value = (object)r.Category ?? DBNull.Value;
                    pCls.Value = (object)r.ElementClass ?? DBNull.Value;
                    pTn.Value  = (object)r.TypeName ?? DBNull.Value;
                    pTid.Value = r.TypeId;
                    pVid.Value = r.ViewId.HasValue ? (object)r.ViewId.Value : DBNull.Value;
                    pSn.Value  = (object)r.SheetNumber ?? DBNull.Value;
                    pVn.Value  = (object)r.ViewName ?? DBNull.Value;
                    pH.Value   = (object)r.Hash ?? DBNull.Value;
                    pDj.Value  = (object)r.DataJson ?? DBNull.Value;
                    cmd.ExecuteNonQuery();
                }
            }

            tx.Commit();
        }

        /// <summary>
        /// Reads all metadata key-value pairs from the snapshot.
        /// </summary>
        public Dictionary<string, string> ReadMeta()
        {
            using var conn = Open(writable: false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT key, value FROM snapshot_meta";
            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                dict[reader.GetString(0)] = reader.IsDBNull(1) ? null : reader.GetString(1);
            return dict;
        }

        /// <summary>
        /// Reads all element records from the snapshot.
        /// </summary>
        public List<SnapshotRecord> ReadElements()
        {
            using var conn = Open(writable: false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT unique_id, element_id, category, element_class, type_name, type_id, view_id, sheet_number, view_name, hash, data_json FROM elements";
            var list = new List<SnapshotRecord>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new SnapshotRecord(
                    uniqueId:     reader.GetString(0),
                    elementId:    reader.GetInt64(1),
                    category:     reader.IsDBNull(2) ? null : reader.GetString(2),
                    elementClass: reader.IsDBNull(3) ? null : reader.GetString(3),
                    typeName:     reader.IsDBNull(4) ? null : reader.GetString(4),
                    typeId:       reader.GetInt64(5),
                    viewId:       reader.IsDBNull(6) ? null : (long?)reader.GetInt64(6),
                    sheetNumber:  reader.IsDBNull(7) ? null : reader.GetString(7),
                    viewName:     reader.IsDBNull(8) ? null : reader.GetString(8),
                    hash:         reader.IsDBNull(9) ? null : reader.GetString(9),
                    dataJson:     reader.IsDBNull(10) ? null : reader.GetString(10)
                ));
            }
            return list;
        }

        /// <summary>
        /// Records an acceptance entry in the snapshot file.
        /// </summary>
        public void WriteAcceptance(string uniqueId, string parameter, string acceptedBy, string note, string compareHash)
        {
            using var conn = Open(writable: true);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO acceptances (unique_id, parameter, accepted_by, accepted_at, note, compare_hash)
                VALUES ($uid, $p, $ab, $at, $n, $ch)";
            cmd.Parameters.AddWithValue("$uid", uniqueId);
            cmd.Parameters.AddWithValue("$p", (object)parameter ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$ab", (object)acceptedBy ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("$n", (object)note ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$ch", (object)compareHash ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// Reads all acceptance records from the snapshot.
        /// </summary>
        public List<(string UniqueId, string Parameter, string CompareHash)> ReadAcceptances()
        {
            using var conn = Open(writable: false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT unique_id, parameter, compare_hash FROM acceptances";
            var list = new List<(string, string, string)>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add((
                    reader.GetString(0),
                    reader.IsDBNull(1) ? null : reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2)
                ));
            }
            return list;
        }

        /// <summary>
        /// Reads snapshot summary from a file without loading element data.
        /// </summary>
        public static SnapshotInfo ReadSnapshotInfo(string filePath)
        {
            InitSqlite();
            var csb = new SqliteConnectionStringBuilder { DataSource = filePath, Mode = SqliteOpenMode.ReadOnly };
            using var conn = new SqliteConnection(csb.ConnectionString);
            conn.Open();

            var meta = new Dictionary<string, string>(StringComparer.Ordinal);
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT key, value FROM snapshot_meta";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                    meta[reader.GetString(0)] = reader.IsDBNull(1) ? null : reader.GetString(1);
            }

            return new SnapshotInfo
            {
                FilePath     = filePath,
                DisplayName  = meta.GetValueOrDefault("DisplayName", Path.GetFileNameWithoutExtension(filePath)),
                Notes        = meta.GetValueOrDefault("Notes"),
                SnapshotDate = DateTime.TryParse(meta.GetValueOrDefault("SnapshotDate"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt) ? dt : DateTime.MinValue,
                UserName     = meta.GetValueOrDefault("User"),
                ScopeMode    = meta.GetValueOrDefault("ScopeMode"),
                ScopeDetail  = meta.GetValueOrDefault("ScopeDetail"),
                ElementCount = int.TryParse(meta.GetValueOrDefault("ElementCount"), out var ec) ? ec : 0,
                ModelGuid    = meta.GetValueOrDefault("ModelGUID"),
                IsPinned     = string.Equals(meta.GetValueOrDefault("IsPinned"), "true", StringComparison.OrdinalIgnoreCase),
                FileSize     = new FileInfo(filePath).Length
            };
        }

        /// <summary>
        /// Updates the IsPinned flag in the snapshot metadata.
        /// </summary>
        public void SetPinned(bool pinned)
        {
            using var conn = Open(writable: true);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT OR REPLACE INTO snapshot_meta (key, value) VALUES ('IsPinned', $v)";
            cmd.Parameters.AddWithValue("$v", pinned ? "true" : "false");
            cmd.ExecuteNonQuery();
        }

        private SqliteConnection Open(bool writable)
        {
            var csb = new SqliteConnectionStringBuilder
            {
                DataSource = _filePath,
                Mode = writable ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadOnly
            };
            var conn = new SqliteConnection(csb.ConnectionString);
            conn.Open();
            if (writable)
            {
                using var pragma = conn.CreateCommand();
                pragma.CommandText = "PRAGMA journal_mode=WAL";
                pragma.ExecuteNonQuery();
            }
            return conn;
        }
    }
}
