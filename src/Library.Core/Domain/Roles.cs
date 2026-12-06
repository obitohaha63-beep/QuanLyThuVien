namespace Library.Core;

public static class Roles
{
    public const string Reader = "Reader", Librarian = "Librarian", Manager = "Manager";
    public const string Staff = Librarian + "," + Manager;
}
