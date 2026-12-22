namespace ComputerCatalog.Patterns.Prototype;


public interface IPrototype<T> where T : class
{

    T Clone();
}
