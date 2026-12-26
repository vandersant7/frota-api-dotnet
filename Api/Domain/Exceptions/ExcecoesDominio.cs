namespace FrotaApi.Domain.Exceptions
{
    // Erros de domínio traduzidos para ProblemDetails na borda (endpoints).
    public class ConflitoException(string mensagem) : Exception(mensagem);

    public class NaoEncontradoException(string mensagem) : Exception(mensagem);
}
