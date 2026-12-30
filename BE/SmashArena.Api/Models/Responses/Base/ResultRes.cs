namespace SmashArena.Api.Models.Responses.Base
{
    public class ResultRes<T> : ExecutionRes
    {
        public T? Result { get; set; }
    }
}
