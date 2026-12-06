using System;
using System.IO;
using System.Text;
using Umbral.Application.Progression;

namespace Umbral.Application.Save
{
    public enum ProfileLoadKind
    {
        Missing,
        Loaded,
        RecoveredFromBackup,
        Corrupt,
        NewerSchema
    }

    public sealed class ProfileLoad
    {
        public ProfileLoadKind Kind;
        public ProfileState Profile;
    }

    /// <summary>
    /// profile.json plus .bak and .tmp. A newer schema is left untouched. A corrupt primary falls back to the backup.
    /// A clean profile is written only when the caller asks for one.
    /// </summary>
    public sealed class ProfileStore
    {
        readonly string _directory;
        bool _newerSchema;

        public ProfileStore(string directory)
        {
            if (string.IsNullOrEmpty(directory))
                throw new ArgumentException("Profile directory is required.");
            _directory = directory;
        }

        public string DirectoryPath => _directory;
        public string PrimaryPath => Path.Combine(_directory, "profile.json");
        public string BackupPath => PrimaryPath + ".bak";
        public string TempPath => PrimaryPath + ".tmp";
        public bool WritesBlocked => _newerSchema;

        public ProfileLoad Load()
        {
            Directory.CreateDirectory(_directory);
            _newerSchema = false;
            if (!File.Exists(PrimaryPath) && !File.Exists(BackupPath))
                return new ProfileLoad { Kind = ProfileLoadKind.Missing };

            if (File.Exists(PrimaryPath))
            {
                string primary = ReadText(PrimaryPath);
                if (ProfileCodec.TryRead(primary, out ProfileState profile, out ProfileReadKind kind, out _))
                    return new ProfileLoad { Kind = ProfileLoadKind.Loaded, Profile = profile };
                if (kind == ProfileReadKind.NewerSchema)
                {
                    _newerSchema = true;
                    return new ProfileLoad { Kind = ProfileLoadKind.NewerSchema };
                }
            }

            if (File.Exists(BackupPath))
            {
                string backup = ReadText(BackupPath);
                if (ProfileCodec.TryRead(backup, out ProfileState recovered, out ProfileReadKind backupKind, out _))
                {
                    File.WriteAllText(PrimaryPath, backup);
                    return new ProfileLoad { Kind = ProfileLoadKind.RecoveredFromBackup, Profile = recovered };
                }

                if (backupKind == ProfileReadKind.NewerSchema)
                {
                    _newerSchema = true;
                    return new ProfileLoad { Kind = ProfileLoadKind.NewerSchema };
                }
            }

            return new ProfileLoad { Kind = ProfileLoadKind.Corrupt };
        }

        public bool Save(ProfileState profile)
        {
            if (profile == null)
                return false;
            if (PrimaryIsNewer())
            {
                _newerSchema = true;
                return false;
            }

            if (_newerSchema)
                return false;
            Directory.CreateDirectory(_directory);
            string json = ProfileCodec.Write(profile);
            byte[] bytes = new UTF8Encoding(false).GetBytes(json);
            using (var stream = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }

            if (!File.Exists(PrimaryPath))
            {
                File.Move(TempPath, PrimaryPath);
                return true;
            }

            try
            {
                File.Replace(TempPath, PrimaryPath, BackupPath);
            }
            catch (PlatformNotSupportedException)
            {
                ReplaceByCopy();
            }
            catch (IOException)
            {
                ReplaceByCopy();
            }

            return true;
        }

        bool PrimaryIsNewer()
        {
            if (!File.Exists(PrimaryPath))
                return false;
            ProfileCodec.TryRead(ReadText(PrimaryPath), out _, out ProfileReadKind kind, out _);
            return kind == ProfileReadKind.NewerSchema;
        }

        void ReplaceByCopy()
        {
            File.Copy(PrimaryPath, BackupPath, true);
            File.Copy(TempPath, PrimaryPath, true);
            File.Delete(TempPath);
        }

        static string ReadText(string path)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException)
            {
                return string.Empty;
            }
        }
    }
}
