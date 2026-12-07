using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.UI.Xaml;

namespace Nodify.Interactivity;

public partial class InputProcessor
{
    /// <summary>Creates a per-control set of handlers from the current registered factories.</summary>
    public sealed class Shared<TElement> : InputProcessor, IInputHandler, IInputReset where TElement : FrameworkElement
    {
        private static readonly Lock Gate = new();
        private static readonly List<(Type Type, Func<TElement, IInputHandler> Create)> Factories = new();

        static Shared()
        {
            if (typeof(TElement) == typeof(NodifyEditor))
                EditorState.RegisterDefaultHandlers();
            else if (typeof(TElement) == typeof(ItemContainer))
                ContainerState.RegisterDefaultHandlers();
            else if (typeof(TElement) == typeof(Connector))
                ConnectorState.RegisterDefaultHandlers();
            else if (typeof(TElement) == typeof(BaseConnection))
                ConnectionState.RegisterDefaultHandlers();
            else if (typeof(TElement) == typeof(Minimap))
                MinimapState.RegisterDefaultHandlers();
        }

        public Shared(TElement element)
        {
            (Type Type, Func<TElement, IInputHandler> Create)[] snapshot;
            lock (Gate)
                snapshot = Factories.ToArray();
            foreach (var factory in snapshot)
                AddHandler(factory.Create(element));
        }

        bool IInputHandler.ProcessHandledEvents => false;

        public void HandleEvent(InputEventArgs e) => ProcessEvent(e);
        void IInputReset.ResetInput() => ResetHandlers();

        public static void RegisterHandlerFactory<THandler>(Func<TElement, THandler> factory) where THandler : IInputHandler
        {
            ArgumentNullException.ThrowIfNull(factory);
            lock (Gate)
            {
                if (Factories.Exists(entry => entry.Type == typeof(THandler)))
                    throw new InvalidOperationException($"An input handler of type '{typeof(THandler)}' has already been registered.");

                Factories.Add((typeof(THandler), element => factory(element)));
            }
        }

        public static void RemoveHandlerFactory<THandler>()
        {
            lock (Gate)
                Factories.RemoveAll(entry => entry.Type == typeof(THandler));
        }

        public static void ReplaceHandlerFactory<THandler>(Func<TElement, THandler> factory) where THandler : IInputHandler
        {
            ArgumentNullException.ThrowIfNull(factory);
            lock (Gate)
            {
                int index = Factories.FindIndex(entry => entry.Type == typeof(THandler));
                Factories[index] = (typeof(THandler), element => factory(element));
            }
        }

        public static void ClearHandlerFactories()
        {
            lock (Gate)
                Factories.Clear();
        }
    }
}
