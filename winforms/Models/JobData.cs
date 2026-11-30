using System.Collections.Generic;

namespace TrustMaint.Models
{
    /// <summary>Sample hospital maintenance jobs (7 — Urgent &amp; Routine), identical to the HTML prototype.</summary>
    public static class JobData
    {
        public static List<Job> CreateJobs()
        {
            long now = AppState.NowMs();

            return new List<Job>
            {
                new Job
                {
                    Id = "JOB-204", Priority = "Urgent", Status = "Open",
                    Building = "Building A", Floor = "Floor 3", Ward = "Ward 3B", Bed = "Bed 4",
                    ReportedTime = "08:15", ReportedBy = "Sr. Nurse E. Clarke (Ext. 4412)",
                    AssetTag = "MED-GAS-O2-3B04",
                    EquipmentModel = "BeaconMedaes Gem 10 Wall O2 Outlet",
                    PermitRequired = "Medical Gas Permit-to-Work (MGPS-04)",
                    FaultDescription = "Primary wall-mounted oxygen outlet valve leaking continuously with audible hiss at bedside manifold. Nursing staff reported pressure drop during routine morning check; backup portable cylinder currently in use for patient.",
                    SafetyNotes = "ISOLATE O2 ZONE VALVE (AVSU-3B) BEFORE WORK. No open flames or oil-based lubricants.",
                    SafetyCheckLabel = "Confirm: O2 zone valve (AVSU-3B) isolated & line pressure bled",
                    PinX = 258, PinY = 42
                },
                new Job
                {
                    Id = "JOB-209", Priority = "Urgent", Status = "Open",
                    Building = "Building A", Floor = "Floor 1", Ward = "ICU North", Bed = "Bay 2",
                    ReportedTime = "08:42", ReportedBy = "Charge Nurse D. Patel (Ext. 4108)",
                    AssetTag = "NC-ICU-N02",
                    EquipmentModel = "Static Systems Ultima Bedhead Call Unit",
                    PermitRequired = "Clinical Area Low-Voltage Isolation",
                    FaultDescription = "Nurse call emergency pull-cord and bedside pear-push button unresponsive at Bay 2 console. Central nursing station indicator fails to chime when triggered; requires urgent continuity test and socket replacement.",
                    SafetyNotes = "Confirm backup call bell active with charge nurse before disconnecting low-voltage panel.",
                    SafetyCheckLabel = "Confirm: Backup bedside call bell verified active with charge nurse",
                    PinX = 95, PinY = 36
                },
                new Job
                {
                    Id = "JOB-212", Priority = "Urgent", Status = "Open",
                    Building = "Building B", Floor = "Floor 2", Ward = "Surgical Recovery", Bed = "Bed 7",
                    ReportedTime = "09:00", ReportedBy = "ODA M. Al-Khalifa (Ext. 5204)",
                    AssetTag = "VAC-REG-SR07",
                    EquipmentModel = "Ohio Medical High-Vacuum Suction Regulator",
                    PermitRequired = "Infection Control & Bio-Trap Clearance",
                    FaultDescription = "Medical vacuum suction regulator failing to hold negative pressure above -15 kPa despite full wall-valve opening. Suspected internal diaphragm tear or clogged hydrophobic filter canister.",
                    SafetyNotes = "Wear nitrile gloves and eye protection; verify bio-trap filter is sealed prior to removal.",
                    SafetyCheckLabel = "Confirm: Nitrile PPE worn & bio-trap canister sealed before removal",
                    PinX = 225, PinY = 86
                },
                new Job
                {
                    Id = "JOB-215", Priority = "Routine", Status = "Open",
                    Building = "Building A", Floor = "Floor 2", Ward = "Corridor B", Bed = "N/A",
                    ReportedTime = "09:05", ReportedBy = "Ward Clerk S. Jenkins (Ext. 4201)",
                    AssetTag = "LGT-LED-2B14",
                    EquipmentModel = "Thorn Omega Pro 600x600 Recessed LED Panel",
                    PermitRequired = "LV Circuit Lock-Off (DB-2B)",
                    FaultDescription = "Overhead 600x600 LED ceiling luminaire flickering intermittently outside clean linen store. Driver unit likely failing under thermal load; inspect DALI ballast and replace if faulty.",
                    SafetyNotes = "Isolate lighting circuit MCB-2B at sub-distribution board and lock off before opening diffuser.",
                    SafetyCheckLabel = "Confirm: Lighting circuit MCB-2B isolated & locked off at board",
                    PinX = 165, PinY = 62
                },
                new Job
                {
                    Id = "JOB-218", Priority = "Routine", Status = "Open",
                    Building = "Building C", Floor = "Ground", Ward = "Radiology Waiting", Bed = "N/A",
                    ReportedTime = "09:20", ReportedBy = "Radiographer H. Mansoor (Ext. 6110)",
                    AssetTag = "FD-MAG-C02",
                    EquipmentModel = "Geze TS 5000 Electro-Magnetic Hold-Open Closer",
                    PermitRequired = "Fire Alarm Loop Notification (Estates Desk)",
                    FaultDescription = "Automatic double-leaf corridor fire door magnetic hold-open latch failing to engage on right leaf. Armature plate misaligned after trolley impact; realign keeper and verify release on fire alarm test.",
                    SafetyNotes = "Verify fire alarm loop is in normal state with Estates Control before testing latch release.",
                    SafetyCheckLabel = "Confirm: Fire alarm loop confirmed normal with Estates Control",
                    PinX = 270, PinY = 78
                },
                new Job
                {
                    Id = "JOB-221", Priority = "Routine", Status = "In Progress",
                    Building = "Building B", Floor = "Floor 4", Ward = "Ward 4A", Bed = "Bed 11",
                    ReportedTime = "07:50", ReportedBy = "HCA R. Morales (Ext. 5411)",
                    AssetTag = "TMV3-4A11",
                    EquipmentModel = "Horne Optitherm Thermostatic Clinical Tap",
                    PermitRequired = "Water Hygiene / Legionella Flush Log",
                    FaultDescription = "Thermostatic mixing valve delivering lukewarm water (31°C) at clinical handwash basin. Descale inlet strainers, recalibrate TMV3 cartridge to 39–41°C, and log thermal flush.",
                    SafetyNotes = "Isolate hot and cold supply stops under basin; test outlet temperature (<41°C) before handover.",
                    SafetyCheckLabel = "Confirm: Hot & cold under-basin isolation valves closed",
                    PinX = 112, PinY = 84,
                    // Already paused for 45 s after 14:32 of active work (same as the HTML seed)
                    TimerState = TimerState.Paused,
                    StartTimestamp = now - (14 * 60 + 32) * 1000L - 45000L,
                    PauseStartedAt = now - 45000L,
                    PauseReason = "Collecting parts"
                },
                new Job
                {
                    Id = "JOB-224", Priority = "Routine", Status = "Open",
                    Building = "Building C", Floor = "Floor 1", Ward = "Outpatients Clinic 3", Bed = "Exam Room 2",
                    ReportedTime = "09:40", ReportedBy = "Clinic Sister N. Vance (Ext. 6302)",
                    AssetTag = "SAN-DISP-C103",
                    EquipmentModel = "Deb Stoko 1L Wall-Mounted Sanitiser Dispenser",
                    PermitRequired = "Standard Wall-Scan Clearance",
                    FaultDescription = "Wall-mounted alcohol gel sanitiser dispenser backplate loose on plasterboard partition beside clinical washbasin. Re-anchor with heavy-duty cavity fixings and verify drip tray clearance.",
                    SafetyNotes = "Check behind wall cavity for concealed conduit/pipework before drilling.",
                    SafetyCheckLabel = "Confirm: Partition scanned clear of concealed cables & pipework",
                    PinX = 240, PinY = 44
                }
            };
        }
    }
}
