// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client._BW.Phone; // BW
using Content.Client.Stylesheets; // BW
using Content.Client.UserInterface.Controls;
using Content.Trauma.Shared.Phones;

namespace Content.Trauma.Client.Phones.UI;

[GenerateTypedNameReferences]
public sealed partial class PhoneMenu : FancyWindow
{
    [Dependency] private IPrototypeManager _prototype = default!;
    public event Action<int>? OnKeypadButtonPressed;
    public event Action<int>? OnPhoneBookButtonPressed;
    public event Action? OnClearButtonPressed;
    public event Action? OnEnterButtonPressed;

    private readonly Dictionary<string, Control> _categoryContainers = new();

    public PhoneMenu()
    {
        IoCManager.InjectDependencies(this);
        RobustXamlLoader.Load(this);
        // BW start
        Dial.OnDigit += digit =>
        {
            if (DialNumber.Number.Length < PhoneNumberWindow.Digits)
                OnKeypadButtonPressed?.Invoke(digit);
        };
        ClearButton.OnPressed += _ => OnClearButtonPressed?.Invoke();
        CallButton.OnPressed += _ => OnEnterButtonPressed?.Invoke();
        // BW end
        FillCategories();
    }

    // BW start
    public string Number
    {
        get => DialNumber.Number;
        set => DialNumber.Number = value;
    }

    public void SetOwnNumber(int? number)
    {
        Dial.Card = number?.ToString() ?? "---";
    }
    // BW end

    private void FillCategories()
    {
        var sorted = _prototype.EnumeratePrototypes<PhoneCategoryPrototype>()
            .OrderBy(p => p.Index)
            .ToList();

        foreach (var prototype in sorted)
        {
            if (prototype.HideInPhonebook)
                continue;

            // BW start: a page with headings, empty ones are left out
            var container = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, Visible = false };
            container.AddChild(new Label { Text = Loc.GetString(prototype.Text), StyleClasses = { DeviceClass.InkHeading }, SetHeight = PhonePad.Line, VAlign = Label.VAlignMode.Bottom });
            PhoneBookContainer.AddChild(container);
            // BW end
            _categoryContainers[prototype.ID] = container;
        }
    }

    public void ClearPhoneBook()
    {
        EmptyBook.Visible = true; // BW
        foreach (var container in _categoryContainers.Values)
        {
            // BW start: the heading stays
            while (container.ChildCount > 1)
            {
                container.RemoveChild(container.GetChild(1));
            }

            container.Visible = false;
            // BW end
        }
    }

    public void AddPhoneBookLabel(string name, string category, int phonenumber)
    {
        if (!_categoryContainers.TryGetValue(category, out var container))
            return;

        // BW start
        EmptyBook.Visible = false;
        container.Visible = true;
        var btn = new Button
        {
            StyleClasses = { DeviceClass.PaperRow },
            SetHeight = PhonePad.Line,
            ToolTip = name,
            Children =
            {
                new BoxContainer
                {
                    Children =
                    {
                        new Label { Text = name, ClipText = true, HorizontalExpand = true, StyleClasses = { DeviceClass.Ink } },
                        new Label { Text = phonenumber.ToString(), StyleClasses = { DeviceClass.Ink }, SetWidth = PhonePad.Numbers },
                    },
                },
            },
        };
        // BW end
        btn.OnPressed += _ => OnPhoneBookButtonPressed?.Invoke(phonenumber);
        container.AddChild(btn);
    }
}
