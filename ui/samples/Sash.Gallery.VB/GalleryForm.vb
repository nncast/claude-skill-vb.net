Imports Sash.UI.Controls
Imports Sash.UI.Theming

Public Class GalleryForm
    Inherits Form

    Private isDark As Boolean

    Public Sub New()
        SuspendLayout()
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        Text = "Sash.UI gallery"
        Icon = Icon.ExtractAssociatedIcon(GetType(GalleryForm).Assembly.Location)
        Font = New Font("Segoe UI", 10.2F)
        ClientSize = New Size(996, 540)
        StartPosition = FormStartPosition.CenterScreen

        Dim buttons As New SashCard() With {.Title = "Buttons", .Location = New Point(24, 24), .Size = New Size(212, 492)}
        AddButton(buttons, "&Save", SashButtonVariant.Primary, 56)
        ' One icon, tinted to match each label.
        Dim plus = PlusIcon()
        Dim add = AddButton(buttons, "&Add item", SashButtonVariant.Secondary, 108)
        add.Image = plus
        add.TintImage = True
        AddButton(buttons, "&Delete", SashButtonVariant.Destructive, 160)
        AddButton(buttons, "&Cancel", SashButtonVariant.Quiet, 212)
        Dim custom = AddButton(buttons, "Custom fill", SashButtonVariant.Primary, 264)
        custom.AccentOverride = Color.Gold
        AddButton(buttons, "&Void order", SashButtonVariant.DestructiveOutline, 316)
        Dim list = AddButton(buttons, "Show a &list", SashButtonVariant.Secondary, 368)
        AddHandler list.Click, Sub() ShowOrders()

        Dim fields As New SashCard() With {.Title = "Text", .Location = New Point(260, 24), .Size = New Size(344, 492)}
        fields.Controls.Add(New SashTextBox() With {.LabelText = "Product name", .Text = "5 gallon refill", .Location = New Point(16, 56), .Size = New Size(312, 84)})
        fields.Controls.Add(New SashTextBox() With {.LabelText = "Email", .Text = "ana@", .ErrorText = "Enter the whole address", .Location = New Point(16, 148), .Size = New Size(312, 84)})
        fields.Controls.Add(New SashTextBox() With {.LabelText = "Password", .Text = "secret", .UseSystemPasswordChar = True, .HintText = "At least 8 characters", .Location = New Point(16, 240), .Size = New Size(312, 84)})

        fields.Controls.Add(New SashTextBox() With {.LabelText = "Address", .Multiline = True, .Text = "Purok 1, Brgy. San Isidro" & vbCrLf & "Green gate beside the store", .HintText = "As many lines as you need", .Location = New Point(16, 332), .Size = New Size(312, 144)})

        Dim toggle As New SashButton() With {.Text = "Switch theme", .Variant = SashButtonVariant.Secondary, .Location = New Point(16, 436), .Size = New Size(180, 40)}
        AddHandler toggle.Click, Sub() SwitchTheme()
        buttons.Controls.Add(toggle)

        Dim pickers As New SashCard() With {.Title = "Choices", .Location = New Point(628, 24), .Size = New Size(344, 492)}
        Dim category As New SashComboBox() With {.LabelText = "Category", .Location = New Point(16, 56), .Size = New Size(312, 84)}
        category.Items.AddRange(New Object() {"Water", "Container", "Dispenser"})
        category.SelectedIndex = 0
        pickers.Controls.Add(category)
        pickers.Controls.Add(New SashNumberBox() With {.LabelText = "Price", .DecimalPlaces = 2, .ThousandsSeparator = True, .Increment = 5D, .Value = 35D, .HintText = "In pesos", .Location = New Point(16, 148), .Size = New Size(312, 84)})
        pickers.Controls.Add(New SashDateBox() With {.LabelText = "Delivery date", .Value = New Date(2026, 12, 28), .HintText = "Type it, or press F4", .Location = New Point(16, 240), .Size = New Size(150, 84)})
        pickers.Controls.Add(New SashTimeBox() With {.LabelText = "Time", .Value = New TimeSpan(9, 30, 0), .HintText = "930 or 9:30 AM", .Location = New Point(178, 240), .Size = New Size(150, 84)})

        Dim rider As New SashComboBox() With {.LabelText = "Rider", .Location = New Point(16, 332), .Size = New Size(312, 84)}
        rider.Items.AddRange(New Object() {"Ana", "Ben"})
        pickers.Controls.Add(rider)
        Dim check As New SashButton() With {.Text = "Check the rider", .Variant = SashButtonVariant.Secondary, .Location = New Point(16, 436), .Size = New Size(180, 40)}
        AddHandler check.Click, Sub() SashField.AllFilled(rider)
        pickers.Controls.Add(check)

        Controls.Add(buttons)
        Controls.Add(pickers)
        Controls.Add(fields)
        ResumeLayout(True)
        SashTheme.Apply(SashTheme.Light(), Me)
    End Sub

    Public Sub SwitchTheme()
        isDark = Not isDark
        SashTheme.Apply(If(isDark, SashTheme.Dark(), SashTheme.Light()), Me)
    End Sub

    Private Sub ShowOrders()
        Using orders As New OrdersForm()
            orders.ShowDialog(Me)
        End Using
    End Sub

    Private Function PlusIcon() As Bitmap
        Dim size As Integer
        Using screen = CreateGraphics()
            size = CInt(16 * screen.DpiX / 96)
        End Using
        Dim icon As New Bitmap(size, size)
        Using g = Graphics.FromImage(icon), pen As New Pen(Color.Black, size / 8.0F)
            g.DrawLine(pen, size \ 2, 2, size \ 2, size - 2)
            g.DrawLine(pen, 2, size \ 2, size - 2, size \ 2)
        End Using
        Return icon
    End Function

    Private Shared Function AddButton(card As SashCard, caption As String, kind As SashButtonVariant, top As Integer) As SashButton
        Dim button As New SashButton() With {.Text = caption, .Variant = kind, .Location = New Point(16, top), .Size = New Size(180, 40)}
        card.Controls.Add(button)
        Return button
    End Function
End Class
