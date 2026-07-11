namespace AvSchool.App;

/// <summary>Centralized Shell route names. Every mutating page registered here must also independently
/// re-check permissions in its ViewModel init — Shell flyout/tab visibility is UX, not the security
/// boundary.</summary>
public static class Routes
{
    public const string Setup = "setup";
    public const string Login = "login";
    public const string Dashboard = "dashboard";
    public const string Students = "students";
    public const string Fees = "fees";
    public const string Hostel = "hostel";
    public const string More = "more";
    public const string SchoolSettings = "schoolsettings";
    public const string FeeStructure = "feestructure";
    public const string FeeCategoryRates = "feecategoryrates";
    public const string StudentDetail = "studentdetail";
    public const string StudentEdit = "studentedit";
    public const string Admission = "admission";
    public const string AdmissionSummary = "admissionsummary";
    public const string ClassPromotion = "classpromotion";
    public const string FeeCollectionSearch = "feecollectionsearch";
    public const string FeeCollection = "feecollection";
    public const string Receipt = "receipt";
    public const string RecentReceipts = "recentreceipts";
    public const string RoomList = "roomlist";
    public const string RoomEdit = "roomedit";
    public const string HostelAllotmentSearch = "hostelallotmentsearch";
    public const string HostelAllotment = "hostelallotment";
    public const string ReportsHome = "reportshome";
    public const string StudentListReport = "studentlistreport";
    public const string FeeCollectionReport = "feecollectionreport";
    public const string PendingFeesReport = "pendingfeesreport";
    public const string RoomOccupancyReport = "roomoccupancyreport";
    public const string HostelAllotmentsReport = "hostelallotmentsreport";
    public const string BackupRestore = "backuprestore";
}
