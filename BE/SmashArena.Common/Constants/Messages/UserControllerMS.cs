namespace SmashArena.Common.Constants.Messages
{
    public static class UserControllerMS
    {
        public struct GetList
        {
            public const string Exception = "User.GetList.Exception";
        }

        public struct Get
        {
            public const string NotFound = "User.Get.NotFound";
            public const string Exception = "User.Get.Exception";
        }

        public struct Create
        {
            public const string UserNameTaken = "User.Create.UserNameTaken";
            public const string EmailTaken = "User.Create.EmailTaken";
            public const string Exception = "User.Create.Exception";
        }

        public struct ChangeRole
        {
            public const string NotFound = "User.ChangeRole.NotFound";
            public const string LastAdmin = "User.ChangeRole.LastAdmin";
            public const string Conflict = "User.ChangeRole.Conflict";
            public const string Exception = "User.ChangeRole.Exception";
        }

        public struct Deactivate
        {
            public const string NotFound = "User.Deactivate.NotFound";
            public const string Self = "User.Deactivate.Self";
            public const string LastAdmin = "User.Deactivate.LastAdmin";
            public const string Conflict = "User.Deactivate.Conflict";
            public const string Exception = "User.Deactivate.Exception";
        }

        public struct Activate
        {
            public const string NotFound = "User.Activate.NotFound";
            public const string Conflict = "User.Activate.Conflict";
            public const string Exception = "User.Activate.Exception";
        }

        public struct ResetPassword
        {
            public const string NotFound = "User.ResetPassword.NotFound";
            public const string Conflict = "User.ResetPassword.Conflict";
            public const string Exception = "User.ResetPassword.Exception";
        }

        public struct Unlock
        {
            public const string NotFound = "User.Unlock.NotFound";
            public const string Conflict = "User.Unlock.Conflict";
            public const string Exception = "User.Unlock.Exception";
        }

        public struct RemoveAvatar
        {
            public const string NotFound = "User.RemoveAvatar.NotFound";
            public const string Exception = "User.RemoveAvatar.Exception";
        }

        public struct Avatar
        {
            public const string NotFound = "User.Avatar.NotFound";
            public const string Exception = "User.Avatar.Exception";
        }
    }
}
