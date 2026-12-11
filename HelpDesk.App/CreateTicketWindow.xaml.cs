using System;
using System.Collections.Generic;
using System.Windows;
using HelpDesk.Core;
using HelpDesk.Data;

namespace HelpDesk.App
{
    public partial class CreateTicketWindow : Window
    {
        private readonly TicketService _ticketService;
        private readonly EmployeeRepository _employeeRepo;
        private readonly EquipmentRepository _equipmentRepo;

        public CreateTicketWindow(TicketService ticketService, EmployeeRepository employeeRepo, EquipmentRepository equipmentRepo)
        {
            InitializeComponent();
            _ticketService = ticketService;
            _employeeRepo = employeeRepo;
            _equipmentRepo = equipmentRepo;

            Loaded += CreateTicketWindow_Loaded;
        }

        private async void CreateTicketWindow_Loaded(object sender, RoutedEventArgs e)
        {
            List<Employee> employees = await _employeeRepo.GetActiveAsync();
            AuthorCombo.ItemsSource = employees;
            if (employees.Count > 0)
            {
                AuthorCombo.SelectedIndex = 0;
            }

            List<Equipment> equipments = await _equipmentRepo.GetActiveAsync();
            EquipmentCombo.ItemsSource = equipments;
            if (equipments.Count > 0)
            {
                EquipmentCombo.SelectedIndex = 0;
            }

            PriorityCombo.Items.Add(Priority.Low);
            PriorityCombo.Items.Add(Priority.Normal);
            PriorityCombo.Items.Add(Priority.High);
            PriorityCombo.Items.Add(Priority.Critical);
            PriorityCombo.SelectedItem = Priority.Normal;
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Employee author = AuthorCombo.SelectedItem as Employee;
                if (author == null)
                {
                    MessageBox.Show("Выберите автора заявки.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Equipment eq = EquipmentCombo.SelectedItem as Equipment;
                if (eq == null)
                {
                    MessageBox.Show("Выберите оборудование.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Ticket ticket = new Ticket();
                ticket.AuthorId = author.Id;
                ticket.EquipmentId = eq.Id;
                ticket.Title = TitleBox.Text;
                ticket.Description = DescriptionBox.Text;
                ticket.Priority = (Priority)PriorityCombo.SelectedItem;

                await _ticketService.CreateTicketAsync(ticket, DateTimeOffset.UtcNow);
                DialogResult = true;
                Close();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка проверки", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
