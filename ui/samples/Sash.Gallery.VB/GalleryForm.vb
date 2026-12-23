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
        ClientSize = New Size(760, 440)
        StartPosition = FormStartPosition.CenterScreen

        Dim buttons As New SashCard() With {.Title = "Buttons", .Location = New Point(24, 24), .Size = New Size(344, 392)}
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
        AddButton(buttons, "Unavailable", SashButtonVariant.Primary, 316).Enabled = False

        Dim fields As New SashCard() With {.Title = "Fields", .Location = New Point(392, 24), .Size = New Size(344, 392)}
        fields.Controls.Add(New SashTextBox() With {.LabelText = "Product name", .Text = "5 gallon refill", .Location = New Point(16, 56), .Size = New Size(312, 84)})
        fields.Controls.Add(New SashTextBox() With {.LabelText = "Price", .Text = "abc", .ErrorText = "Enter a number, such as 35.00", .Location = New Point(16, 148), .Size = New Size(312, 84)})
        fields.Controls.Add(New SashTextBox() With {.LabelText = "Password", .Text = "secret", .UseSystemPasswordChar = True, .HintText = "At least 8 characters", .Location = New Point(16, 240), .Size = New Size(312, 84)})

        Dim toggle As New SashButton() With {.Text = "Switch theme", .Variant = SashButtonVariant.Secondary, .Location = New Point(16, 336), .Size = New Size(140, 40)}
        AddHandler toggle.Click, Sub() SwitchTheme()
        fields.Controls.Add(toggle)

        Controls.Add(buttons)
        Controls.Add(fields)
        ResumeLayout(True)
        SashTheme.Apply(SashTheme.Light(), Me)
    End Sub

    Public Sub SwitchTheme()
        isDark = Not isDark
        SashTheme.Apply(If(isDark, SashTheme.Dark(), SashTheme.Light()), Me)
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
