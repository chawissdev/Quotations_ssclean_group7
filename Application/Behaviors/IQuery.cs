using MediatR;
namespace Application.Behaviors;
public interface IQuery<out TResponse> : IRequest<TResponse>
{
}