namespace SmashArena.Common.Constants.Messages
{
    // The pattern for every feature: one <Feature>ControllerMS class, one struct
    // per action, "<Feature>.<Action>.<Reason>" values.
    public static class ExampleControllerMS
    {
        public struct GetList
        {
            public const string InvalidSortColumn = "Example.GetList.InvalidSortColumn";
            public const string Exception = "Example.GetList.Exception";
        }

        public struct Get
        {
            public const string NotFound = "Example.Get.NotFound";
            public const string Exception = "Example.Get.Exception";
        }

        public struct Create
        {
            public const string NameTaken = "Example.Create.NameTaken";
            public const string Exception = "Example.Create.Exception";
        }

        public struct Update
        {
            public const string NotFound = "Example.Update.NotFound";
            public const string NameTaken = "Example.Update.NameTaken";
            public const string Conflict = "Example.Update.Conflict";
            public const string Exception = "Example.Update.Exception";
        }

        public struct Delete
        {
            public const string NotFound = "Example.Delete.NotFound";
            public const string Exception = "Example.Delete.Exception";
        }

        public struct Upload
        {
            public const string Failed = "Example.Upload.Failed";
            public const string Exception = "Example.Upload.Exception";
        }

        public struct Export
        {
            public const string Exception = "Example.Export.Exception";
        }
    }
}
