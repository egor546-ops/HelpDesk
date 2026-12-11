using System;
using System.Collections.Generic;
using System.Windows;
using HelpDesk.Core;
using HelpDesk.Data;

namespace HelpDesk.App
{
    public partial class ActionWindow : Window
    {
        private readonly TicketService _ticketService;
        private readonly EmployeeRepository _employeeRepo;
        private readonly Ticket _ticket;
        private readonly bool _isAssignMode;

        public ActionWindow(TicketService ticketService, EmployeeRepository employeeRepo, Ticket ticket, bool isAssignMode)
        {
            InitializeComponent();
            _ticketService = ticketService;
            _employeeRepo = employeeRepo;
            _ticket = ticket;
            _isAssignMode = isAssignMode;

            Loaded += ActionWindow_Loaded;
        }

        private async void ActionWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (_isAssignMode)
            {
                Title = "Назначение исполнителя";
                HeaderLabel.Text = "Выберите исполнителя для заявки №" + _ticket.Id + ":";
                List<Employee> employees = await _employeeRepo.GetActiveAsync();
                ChoiceCombo.DisplayMemberPath = "FullName";
                ChoiceCombo.ItemsSource = employees;
                if (employees.Count > 0)
                {
                    ChoiceCombo.SelectedIndex = 0;
                }
            }
            else
            {
                Title = "Смена статуса";
                HeaderLabel.Text = "Текущий статус: " + _ticket.Status + ". Выберите новый:";
                ChoiceCombo.Items.Add(Status.New);
                ChoiceCombo.Items.Add(Status.InProgress);
                ChoiceCombo.Items.Add(Status.Resolved);
                ChoiceCombo.Items.Add(Status.Closed);
                ChoiceCombo.Items.Add(Status.Cancelled);
                ChoiceCombo.SelectedItem = _ticket.Status;
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_isAssignMode)
                {
                    Employee emp = ChoiceCombo.SelectedItem as Employee;
                    if (emp == null)
                    {
                        MessageBox.Show("Выберите исполнителя.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    await _ticketService.AssignExecutorAsync(_ticket.Id, emp.Id);
                }
                else
                {
                    Status newStatus = (Status)ChoiceCombo.SelectedItem;
                    await _ticketService.ChangeStatusAsync(_ticket.Id, newStatus, 1, DateTimeOffset.UtcNow);
                }

                DialogResult = true;
                Close();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message, "Недопустимое действие", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(ex.Message, "Не найдено", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
