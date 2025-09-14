namespace Win_Forms_App.Data;

internal static class DbConnections
{
    // Enable MultipleActiveResultSets to prevent nested reader issues
    private const string Mars = ";MultipleActiveResultSets=True;Trust Server Certificate=True";

    private static string Attach(string file)
        => $@"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\DataBase\{file};Integrated Security=True{Mars}";

    public static string Diet => Attach("Dieat.mdf");
    public static string Employees => Attach("Employees.mdf");
    public static string Foods => Attach("Foods.mdf");
    public static string Patients => Attach("patients.mdf");
    public static string Importent => Attach("Importent.mdf");
    public static string Log => Attach("Log.mdf");
    public static string Medical => Attach("MedicalandSnapshots.mdf");
}
