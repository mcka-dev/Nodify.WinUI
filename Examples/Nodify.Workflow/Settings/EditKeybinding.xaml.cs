using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Nodify.Workflow.Settings
{
    /// <summary>
    /// Interaction logic for EditKeybinding.xaml
    /// </summary>
    public partial class EditKeybinding : UserControl
    {
        private bool _isEditing;

        public EditKeybinding()
        {
            InitializeComponent();

            LostFocus += EditKeybinding_LostFocus;
        }

        private void EditKeybinding_LostFocus(object sender, RoutedEventArgs e)
        {
            StopEditing();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleEditing();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_isEditing)
            {
                var dataContext = (KeyGestureSelectorViewModel)DataContext;

                var key = (e.Key == Key.System) ? e.SystemKey : e.Key;
                e.Handled = true;
                if (key == Key.Escape)
                    StopEditing();
                else if (!e.IsRepeat && !IsModifierKey(key))
                    dataContext.SetShortcut(key, Keyboard.Modifiers);
            }
        }

        private void ToggleEditing()
        {
            if (_isEditing)
            {
                StopEditing();
            }
            else
            {
                StartEditing();
            }
        }

        private void StartEditing()
        {
            EditButton.CaptureMouse();
            EditIcon.Icon = FluentIcons.Common.Icon.PenDismiss;
            EditButton.SetResourceReference(BorderBrushProperty, "AccentFillColorDefaultBrush");
            _isEditing = true;

            Focus();
        }

        private void StopEditing()
        {
            EditButton.ReleaseMouseCapture();
            EditIcon.Icon = FluentIcons.Common.Icon.Edit;
            EditButton.BorderBrush = null;
            _isEditing = false;

        }

        private static bool IsModifierKey(Key key)
        {
            return key == Key.LeftCtrl || key == Key.RightCtrl ||
                   key == Key.LeftShift || key == Key.RightShift ||
                   key == Key.LeftAlt || key == Key.RightAlt ||
                   key == Key.LWin || key == Key.RWin;
        }

    }
}
