Imports System.Collections.Generic
Imports System.Linq
Imports Sash.UI.Controls
Imports Sash.UI.Theming

' A records screen, as most small business apps have: filters above, a list, and actions below.
Public Class OrdersForm
    Inherits Form

    Private ReadOnly search As New SashSearchBox() With {.PlaceholderText = "Search customers", .Location = New Point(24, 24), .Size = New Size(260, 36)}
    Private ReadOnly status As New SashComboBox() With {.Compact = True, .Location = New Point(300, 24), .Size = New Size(170, 36)}
    Private ReadOnly unpaid As New SashCheckBox() With {.Text = "&Unpaid only", .Location = New Point(488, 29)}
    Private ReadOnly orders As New SashListView() With {.Location = New Point(24, 76), .Size = New Size(748, 330), .Sortable = True, .StretchColumn = 1, .EmptyText = "No orders match these filters.", .AccessibleName = "Orders", .MultiSelect = False}
    Private ReadOnly remove As New SashButton() With {.Text = "&Delete", .Variant = SashButtonVariant.DestructiveOutline, .Location = New Point(24, 422), .Size = New Size(110, 40)}
    Private ReadOnly delivery As New SashRadioButton() With {.Text = "De&livery", .Checked = True, .Location = New Point(420, 431)}
    Private ReadOnly pickup As New SashRadioButton() With {.Text = "&Pickup", .Location = New Point(520, 431)}
    Private ReadOnly add As New SashButton() With {.Text = "&New order", .Location = New Point(642, 422), .Size = New Size(130, 40)}

    Private Shared ReadOnly PesoSign As String = ChrW(&H20B1)

    ' Number, customer, date, total, status.
    Private ReadOnly rows As New List(Of String())()

    Public Sub New()
        SuspendLayout()
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        Text = "Orders"
        Font = New Font("Segoe UI", 10.2F)
        ClientSize = New Size(796, 486)
        MinimumSize = New Size(700, 400)
        StartPosition = FormStartPosition.CenterParent
        ShowInTaskbar = False

        rows.Add(New String() {"1042", "Ana Reyes", "12/28/2026", PesoSign & "350.00", "Paid"})
        rows.Add(New String() {"1041", "Benjie Santos", "12/28/2026", PesoSign & "1,120.00", "Unpaid"})
        rows.Add(New String() {"1040", "Carla Mendoza", "12/27/2026", PesoSign & "70.00", "Paid"})
        rows.Add(New String() {"1039", "Dante Cruz", "12/27/2026", PesoSign & "490.00", "Overdue"})
        rows.Add(New String() {"1038", "Elena Bautista", "12/26/2026", PesoSign & "210.00", "Paid"})
        rows.Add(New String() {"1037", "San Isidro Elementary School", "12/26/2026", PesoSign & "2,800.00", "Unpaid"})
        rows.Add(New String() {"1036", "Felix Navarro", "12/23/2026", PesoSign & "35.00", "Paid"})

        orders.Columns.Add("Order", 90)
        orders.Columns.Add("Customer", 200)
        orders.Columns.Add("Date", 120)
        orders.Columns.Add("Total", 120, HorizontalAlignment.Right)
        orders.Columns.Add("Status", 110)
        orders.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        remove.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
        For Each c As Control In New Control() {delivery, pickup, add}
            c.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
        Next

        status.Items.AddRange(New Object() {"Every status", "Paid", "Unpaid", "Overdue"})
        status.SelectedIndex = 0
        status.InnerComboBox.AccessibleName = "Status"

        Controls.AddRange(New Control() {search, status, unpaid, orders, remove, delivery, pickup, add})
        AddHandler search.SearchChanged, Sub() Fill()
        AddHandler status.SelectedIndexChanged, Sub() Fill()
        AddHandler unpaid.CheckedChanged, Sub() Fill()
        AddHandler orders.SelectedIndexChanged, Sub() remove.Enabled = orders.SelectedItems.Count > 0
        AddHandler remove.Click, Sub() DeleteOrder()
        AddHandler add.Click, Sub() AddOrder()
        ResumeLayout(True)
        SashTheme.Apply(Me)
        Fill()
    End Sub

    Public Sub Fill()
        orders.BeginUpdate()
        orders.Items.Clear()
        For Each row In rows
            If row(1).IndexOf(search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase) < 0 Then Continue For
            If status.SelectedIndex > 0 AndAlso row(4) <> status.Text Then Continue For
            If unpaid.Checked AndAlso row(4) = "Paid" Then Continue For
            Dim item = orders.Items.Add(New ListViewItem(row))
            If row(4) = "Overdue" Then orders.SetTone(item, SashTone.Danger)
            If row(4) = "Unpaid" Then orders.SetTone(item, SashTone.Warning)
        Next
        orders.EndUpdate()
        remove.Enabled = False
    End Sub

    Private Sub DeleteOrder()
        Dim number = orders.SelectedItems(0).Text
        If Not SashMessage.Confirm(Me, "Delete order " & number & "? You cannot undo this.", "Delete", SashTone.Danger) Then Exit Sub
        rows.RemoveAll(Function(row) row(0) = number)
        Fill()
        SashToast.Show(Me, "Order " & number & " deleted")
    End Sub

    Private Sub AddOrder()
        Dim number = (rows.Select(Function(row) CInt(row(0))).DefaultIfEmpty(1000).Max() + 1).ToString()
        rows.Insert(0, New String() {number, "Walk-in", Date.Today.ToShortDateString(), PesoSign & "35.00", "Paid"})
        Fill()
        SashToast.Show(Me, "Order " & number & " added for " & If(delivery.Checked, "delivery", "pickup"))
    End Sub
End Class
