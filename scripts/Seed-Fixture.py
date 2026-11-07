"""
TidyUp deterministic test fixture and profile seeder for visual automation.
Seeds isolated TIDYUP_APPDATA profiles with deterministic database records,
settings, monitored folder catalogs, and physical mock directories.
"""

import argparse
import datetime
import json
import os
import sqlite3
import sys
import uuid

EF_MIGRATIONS = [
    ("20261016205228_InitialCreate", "9.0.21"),
    ("20261016205241_AddOperationJournalAndRuleRevisions", "9.0.21"),
]

DDL_SCRIPT = """
CREATE TABLE IF NOT EXISTS "__EFMigrationsLock" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK___EFMigrationsLock" PRIMARY KEY,
    "Timestamp" TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS "ActionLogs" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_ActionLogs" PRIMARY KEY,
    "Timestamp" TEXT NOT NULL,
    "RuleId" TEXT NOT NULL,
    "RuleName" TEXT NOT NULL,
    "FilePath" TEXT NOT NULL,
    "ActionPerformed" TEXT NOT NULL,
    "ResultPath" TEXT NULL,
    "Status" TEXT NOT NULL,
    "ErrorMessage" TEXT NULL
);

CREATE TABLE IF NOT EXISTS "ProcessedFiles" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_ProcessedFiles" PRIMARY KEY,
    "RuleId" TEXT NOT NULL,
    "FilePath" TEXT NOT NULL,
    "FileHash" TEXT NOT NULL,
    "LastProcessed" TEXT NOT NULL,
    "FileSize" INTEGER NOT NULL,
    "IsPending" INTEGER NOT NULL
);

CREATE TABLE IF NOT EXISTS "Rules" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Rules" PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "Description" TEXT NULL,
    "ConfigJson" TEXT NOT NULL,
    "IsEnabled" INTEGER NOT NULL,
    "ExecutionOrder" INTEGER NOT NULL,
    "StopProcessingAfterMatch" INTEGER NOT NULL,
    "CreatedDate" TEXT NOT NULL,
    "ModifiedDate" TEXT NOT NULL,
    "LastRunDate" TEXT NULL,
    "FilesProcessedCount" INTEGER NOT NULL
);

CREATE INDEX IF NOT EXISTS "IX_ActionLogs_RuleId" ON "ActionLogs" ("RuleId");
CREATE INDEX IF NOT EXISTS "IX_ActionLogs_Timestamp" ON "ActionLogs" ("Timestamp");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_ProcessedFiles_FilePath_RuleId" ON "ProcessedFiles" ("FilePath", "RuleId");
CREATE INDEX IF NOT EXISTS "IX_Rules_ExecutionOrder" ON "Rules" ("ExecutionOrder");

CREATE TABLE IF NOT EXISTS "OperationJournal" (
    "OperationId" TEXT NOT NULL CONSTRAINT "PK_OperationJournal" PRIMARY KEY,
    "BatchId" TEXT NOT NULL,
    "Timestamp" TEXT NOT NULL,
    "ActionType" TEXT NOT NULL,
    "OriginalPath" TEXT NOT NULL,
    "TargetPath" TEXT NULL,
    "PreActionHash" TEXT NULL,
    "PostActionHash" TEXT NULL,
    "Status" TEXT NOT NULL,
    "RolledBackAt" TEXT NULL,
    "Details" TEXT NULL,
    "RuleName" TEXT NULL,
    "RuleId" TEXT NULL,
    "RuleRevisionId" TEXT NULL
);

CREATE TABLE IF NOT EXISTS "RuleRevisions" (
    "RevisionId" TEXT NOT NULL CONSTRAINT "PK_RuleRevisions" PRIMARY KEY,
    "RuleId" TEXT NOT NULL,
    "VersionNumber" INTEGER NOT NULL,
    "RuleName" TEXT NOT NULL,
    "Description" TEXT NULL,
    "SerializedRuleJson" TEXT NOT NULL,
    "CreatedAtUtc" TEXT NOT NULL,
    "ChangeDescription" TEXT NULL
);

CREATE INDEX IF NOT EXISTS "IX_OperationJournal_BatchId" ON "OperationJournal" ("BatchId");
CREATE INDEX IF NOT EXISTS "IX_OperationJournal_OriginalPath" ON "OperationJournal" ("OriginalPath");
CREATE INDEX IF NOT EXISTS "IX_OperationJournal_Status" ON "OperationJournal" ("Status");
CREATE INDEX IF NOT EXISTS "IX_OperationJournal_TargetPath" ON "OperationJournal" ("TargetPath");
CREATE INDEX IF NOT EXISTS "IX_OperationJournal_Timestamp" ON "OperationJournal" ("Timestamp");
CREATE INDEX IF NOT EXISTS "IX_RuleRevisions_RuleId" ON "RuleRevisions" ("RuleId");
CREATE INDEX IF NOT EXISTS "IX_RuleRevisions_RuleId_VersionNumber" ON "RuleRevisions" ("RuleId", "VersionNumber");
"""

def create_directory(path):
    os.makedirs(path, exist_ok=True)
    return path

def init_database(db_path):
    con = sqlite3.connect(db_path)
    cur = con.cursor()
    cur.executescript(DDL_SCRIPT)
    for mid, ver in EF_MIGRATIONS:
        cur.execute("INSERT OR IGNORE INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES (?, ?)", (mid, ver))
    con.commit()
    return con

def write_settings(profile_dir, theme="Light", show_wizard=False):
    settings_file = os.path.join(profile_dir, "settings.json")
    data = {
        "SchemaVersion": 2,
        "Theme": theme,
        "ShowFirstRunWizard": show_wizard,
        "DefaultConflictResolution": 1,
        "DebounceDelayMs": 500,
        "LogRetentionDays": 30,
        "AutoCleanupLogs": True,
        "SystemTrayEnabled": True,
        "UseRecycleBinByDefault": True,
        "RequireDestructiveConfirmations": True,
        "MaxConcurrentOperations": 1,
        "ScanBatchSize": 500,
        "DebugLoggingEnabled": False
    }
    with open(settings_file, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)

def write_catalog(profile_dir, standalone_folders=None):
    catalog_file = os.path.join(profile_dir, "monitored_folders.json")
    data = {
        "Version": 1,
        "StandaloneFolders": standalone_folders or [],
        "PausedFolderOverrides": {}
    }
    with open(catalog_file, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)

def seed_profile(profile_dir, mode, theme="Light"):
    create_directory(profile_dir)
    db_path = os.path.join(profile_dir, "tidyup.db")
    con = init_database(db_path)
    cur = con.cursor()
    now_iso = datetime.datetime.utcnow().isoformat()

    if mode == "first-run":
        write_settings(profile_dir, theme=theme, show_wizard=True)
        write_catalog(profile_dir, [])
        con.close()
        return

    if mode == "empty":
        write_settings(profile_dir, theme=theme, show_wizard=False)
        write_catalog(profile_dir, [])
        con.close()
        return

    # Base folder locations for simulated mock file systems
    mock_root = create_directory(os.path.join(profile_dir, "MockFiles"))
    downloads_dir = create_directory(os.path.join(mock_root, "Downloads"))
    archive_dir = create_directory(os.path.join(mock_root, "Archive"))
    staging_dir = create_directory(os.path.join(mock_root, "Staging"))
    invoices_dir = create_directory(os.path.join(mock_root, "Invoices"))

    if mode == "populated-disabled-rule":
        write_settings(profile_dir, theme=theme, show_wizard=False)
        rule_id = str(uuid.uuid4())
        folder_id = str(uuid.uuid4())
        config = {
            "monitoredFolders": [{
                "id": folder_id,
                "path": invoices_dir,
                "includeSubfolders": True,
                "exclusionPatterns": []
            }],
            "conditions": {"$type": "group", "operator": 0, "conditions": [
                {"$type": "fileExtension", "extensions": [".pdf"], "isNegated": False}
            ]},
            "actions": [{
                "$type": "move",
                "destinationPath": archive_dir,
                "conflictResolution": 1,
                "order": 0
            }],
            "triggerType": 0,
            "scheduledTime": None
        }
        cur.execute("""
            INSERT INTO Rules (Id, Name, Description, ConfigJson, IsEnabled, ExecutionOrder, StopProcessingAfterMatch, CreatedDate, ModifiedDate, LastRunDate, FilesProcessedCount)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (rule_id, "Archive Invoices", "Archives incoming PDF invoices into Archive", json.dumps(config), 0, 0, 0, now_iso, now_iso, None, 0))

        standalone = [{
            "Id": folder_id,
            "Path": invoices_dir,
            "IncludeSubfolders": True,
            "ExclusionPatterns": [],
            "IsPaused": False,
            "CreatedDate": now_iso
        }]
        write_catalog(profile_dir, standalone)

    elif mode == "populated-active-rule":
        write_settings(profile_dir, theme=theme, show_wizard=False)
        # Create sample files
        with open(os.path.join(downloads_dir, "quarterly_summary.pdf"), "w") as f:
            f.write("mock pdf content")
        with open(os.path.join(downloads_dir, "installer.exe"), "w") as f:
            f.write("mock binary content")
        with open(os.path.join(downloads_dir, "notes.txt"), "w") as f:
            f.write("mock text note")

        rule_id = str(uuid.uuid4())
        folder_id = str(uuid.uuid4())
        config = {
            "monitoredFolders": [{
                "id": folder_id,
                "path": downloads_dir,
                "includeSubfolders": True,
                "exclusionPatterns": [".tmp", "node_modules"]
            }],
            "conditions": {"$type": "group", "operator": 0, "conditions": [
                {"$type": "fileExtension", "extensions": [".pdf", ".docx"], "isNegated": False}
            ]},
            "actions": [{
                "$type": "move",
                "destinationPath": archive_dir,
                "conflictResolution": 1,
                "order": 0
            }],
            "triggerType": 0,
            "scheduledTime": None
        }
        cur.execute("""
            INSERT INTO Rules (Id, Name, Description, ConfigJson, IsEnabled, ExecutionOrder, StopProcessingAfterMatch, CreatedDate, ModifiedDate, LastRunDate, FilesProcessedCount)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (rule_id, "Organize Downloads", "Sorts incoming downloaded documents to Archive", json.dumps(config), 1, 0, 0, now_iso, now_iso, now_iso, 42))

        # Add recent action log and journal entry
        cur.execute("""
            INSERT INTO ActionLogs (Id, Timestamp, RuleId, RuleName, FilePath, ActionPerformed, ResultPath, Status, ErrorMessage)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (str(uuid.uuid4()), now_iso, rule_id, "Organize Downloads", os.path.join(downloads_dir, "quarterly_summary.pdf"), "Move", os.path.join(archive_dir, "quarterly_summary.pdf"), "Success", None))

        cur.execute("""
            INSERT INTO OperationJournal (OperationId, BatchId, Timestamp, ActionType, OriginalPath, TargetPath, PreActionHash, PostActionHash, Status, RolledBackAt, Details, RuleName, RuleId, RuleRevisionId)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (str(uuid.uuid4()), str(uuid.uuid4()), now_iso, "Move", os.path.join(downloads_dir, "quarterly_summary.pdf"), os.path.join(archive_dir, "quarterly_summary.pdf"), "a1b2c3d4", "a1b2c3d4", "Completed", None, "Success", "Organize Downloads", rule_id, None))

        standalone = [{
            "Id": folder_id,
            "Path": downloads_dir,
            "IncludeSubfolders": True,
            "ExclusionPatterns": [".tmp", "node_modules"],
            "IsPaused": False,
            "CreatedDate": now_iso
        }]
        write_catalog(profile_dir, standalone)

    elif mode == "preview-with-conflict":
        write_settings(profile_dir, theme=theme, show_wizard=False)
        # Create staging files
        file1 = os.path.join(staging_dir, "report.pdf")
        with open(file1, "w") as f:
            f.write("staging report")
        # Pre-create conflicting file in archive
        with open(os.path.join(archive_dir, "report.pdf"), "w") as f:
            f.write("already existing report")

        # Destructive delete target
        temp_file = os.path.join(staging_dir, "scratch.tmp")
        with open(temp_file, "w") as f:
            f.write("temporary data")

        rule_id = str(uuid.uuid4())
        folder_id = str(uuid.uuid4())
        config = {
            "monitoredFolders": [{
                "id": folder_id,
                "path": staging_dir,
                "includeSubfolders": False,
                "exclusionPatterns": []
            }],
            "conditions": {"$type": "group", "operator": 0, "conditions": []},
            "actions": [
                {
                    "$type": "move",
                    "destinationPath": archive_dir,
                    "conflictResolution": 0, # Fail on conflict
                    "order": 0
                },
                {
                    "$type": "delete",
                    "sendToRecycleBin": False, # Permanent delete
                    "order": 1
                }
            ],
            "triggerType": 0,
            "scheduledTime": None
        }
        cur.execute("""
            INSERT INTO Rules (Id, Name, Description, ConfigJson, IsEnabled, ExecutionOrder, StopProcessingAfterMatch, CreatedDate, ModifiedDate, LastRunDate, FilesProcessedCount)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (rule_id, "Staging Ingestion", "Ingests staging files with overwrite conflict and delete", json.dumps(config), 1, 0, 0, now_iso, now_iso, None, 0))

        standalone = [{
            "Id": folder_id,
            "Path": staging_dir,
            "IncludeSubfolders": False,
            "ExclusionPatterns": [],
            "IsPaused": False,
            "CreatedDate": now_iso
        }]
        write_catalog(profile_dir, standalone)

    elif mode in ("history-log-rows", "activity-diagnostics"):
        write_settings(profile_dir, theme=theme, show_wizard=False)
        rule1_id = str(uuid.uuid4())
        rule2_id = str(uuid.uuid4())
        cur.execute("""
            INSERT INTO Rules (Id, Name, Description, ConfigJson, IsEnabled, ExecutionOrder, StopProcessingAfterMatch, CreatedDate, ModifiedDate, LastRunDate, FilesProcessedCount)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (rule1_id, "Downloads Sorter", "Sort downloads", "{}", 1, 0, 0, now_iso, now_iso, now_iso, 150))
        cur.execute("""
            INSERT INTO Rules (Id, Name, Description, ConfigJson, IsEnabled, ExecutionOrder, StopProcessingAfterMatch, CreatedDate, ModifiedDate, LastRunDate, FilesProcessedCount)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (rule2_id, "Temp File Cleaner", "Clean temp files", "{}", 1, 1, 0, now_iso, now_iso, now_iso, 35))

        base_time = datetime.datetime.utcnow()
        sample_logs = [
            ("Move", "quarterly_report.pdf", "Archive/quarterly_report.pdf", "Success", None, rule1_id, "Downloads Sorter"),
            ("Move", "financial_sheet.xlsx", "Archive/financial_sheet.xlsx", "Success", None, rule1_id, "Downloads Sorter"),
            ("Copy", "photo_2026.jpg", "Photos/photo_2026.jpg", "Success", None, rule1_id, "Downloads Sorter"),
            ("Delete", "cache_01.tmp", None, "Success", None, rule2_id, "Temp File Cleaner"),
            ("Delete", "cache_02.tmp", None, "Success", None, rule2_id, "Temp File Cleaner"),
            ("Move", "locked_file.docx", None, "Warning", "File locked by another process; queued for retry", rule1_id, "Downloads Sorter"),
            ("Delete", "access_denied.sys", None, "Error", "Access to system protected path is denied", rule2_id, "Temp File Cleaner"),
            ("Move", "presentation.pptx", "Archive/presentation.pptx", "Success", None, rule1_id, "Downloads Sorter"),
            ("Move", "music_track.mp3", "Audio/music_track.mp3", "Success", None, rule1_id, "Downloads Sorter"),
            ("Rename", "draft_v1.txt", "draft_v2.txt", "Success", None, rule1_id, "Downloads Sorter"),
        ]

        for i, (act, fpath, rpath, status, err, rid, rname) in enumerate(sample_logs):
            t = (base_time - datetime.timedelta(minutes=i * 15)).isoformat()
            cur.execute("""
                INSERT INTO ActionLogs (Id, Timestamp, RuleId, RuleName, FilePath, ActionPerformed, ResultPath, Status, ErrorMessage)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)
            """, (str(uuid.uuid4()), t, rid, rname, f"C:\\Simulated\\{fpath}", act, f"C:\\Simulated\\{rpath}" if rpath else None, status, err))

            cur.execute("""
                INSERT INTO OperationJournal (OperationId, BatchId, Timestamp, ActionType, OriginalPath, TargetPath, PreActionHash, PostActionHash, Status, RolledBackAt, Details, RuleName, RuleId, RuleRevisionId)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
            """, (str(uuid.uuid4()), str(uuid.uuid4()), t, act, f"C:\\Simulated\\{fpath}", f"C:\\Simulated\\{rpath}" if rpath else None, "hash123", "hash123", "Completed" if status == "Success" else "Failed", None, err or "Completed cleanly", rname, rid, None))

        write_catalog(profile_dir, [])

    elif mode == "settings-dirty":
        write_settings(profile_dir, theme=theme, show_wizard=False)
        write_catalog(profile_dir, [])

    con.commit()
    con.close()
    print(f"Fixture seeded successfully in '{profile_dir}' (mode: {mode}, theme: {theme})")

def main():
    parser = argparse.ArgumentParser(description="TidyUp fixture seeder")
    parser.add_argument("--profile", required=True, help="Profile directory to seed")
    parser.add_argument("--mode", default="populated-active-rule",
                        choices=["empty", "first-run", "populated-disabled-rule", "populated-active-rule",
                                 "preview-with-conflict", "history-log-rows", "activity-diagnostics", "settings-dirty"],
                        help="Fixture mode")
    parser.add_argument("--theme", default="Light", choices=["Light", "Dark"], help="Initial theme")
    args = parser.parse_args()

    seed_profile(args.profile, args.mode, args.theme)

if __name__ == "__main__":
    main()
