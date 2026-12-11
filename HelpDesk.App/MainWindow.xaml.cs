using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using HelpDesk.Core;
using HelpDesk.Data;
using Microsoft.Extensions.Configuration;

namespace HelpDesk.App
{
    public partial class MainWindow : Window
    {
        private readonly string _connectionString;
        private readonly TicketRepository _ticketRepo;
        private readonly EmployeeRepository _employeeRepo;
        private readonly EquipmentRepository _equipmentRepo;
        private readonly TicketService _ticketService;
        private bool _isLoaded;

        public MainWindow()
        {
            InitializeComponent();

            ConfigurationBuilder builder = new ConfigurationBuilder();
            builder.AddUserSecrets<MainWindow>();
            IConfigurationRoot config = builder.Build();
            _connectionString = config.GetConnectionString("HelpDeskDb");

            _ticketRepo = new TicketRepository(_connectionString);
            _employeeRepo = new EmployeeRepository(_connectionString);
            _equipmentRepo = new EquipmentRepository(_connectionString);
            _ticketService = new TicketService(_ticketRepo, _employeeRepo);

            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                StatusFilterCombo.Items.Add("Все");
                StatusFilterCombo.Items.Add("New");
                StatusFilterCombo.Items.Add("InProgress");
                StatusFilterCombo.Items.Add("Resolved");
                StatusFilterCombo.Items.Add("Closed");
                StatusFilterCombo.Items.Add("Cancelled");
                StatusFilterCombo.SelectedIndex = 0;

                PriorityFilterCombo.Items.Add("Все");
                PriorityFilterCombo.Items.Add("Low");
                PriorityFilterCombo.Items.Add("Normal");
                PriorityFilterCombo.Items.Add("High");
                PriorityFilterCombo.Items.Add("Critical");
                PriorityFilterCombo.SelectedIndex = 0;

                await LoadEmployeesFilterAsync();

                _isLoaded = true;
                await LoadTicketsAsync();
        }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
}

        private async System.Threading.Tasks.Task LoadEmployeesFilterAsync()
        {
            List<Employee> activeEmployees = await _employeeRepo.GetActiveAsync();
            List<Employee> filterList = new List<Employee>();

            Employee allOption = new Employee();
            allOption.Id = 0;
            allOption.FullName = "Все исполнители";
            filterList.Add(allOption);

            if (activeEmployees != null)
            {
                foreach (Employee emp in activeEmployees)
                {
                    filterList.Add(emp);
                }
            }

            AssigneeFilterCombo.ItemsSource = filterList;
            AssigneeFilterCombo.SelectedIndex = 0;
        }

        private async System.Threading.Tasks.Task LoadTicketsAsync()
        {
            if (!_isLoaded)
            {
                return;
            }

            try
            {
                string statusFilter = "";
                if (StatusFilterCombo.SelectedItem != null)
                {
                    string selectedStatus = StatusFilterCombo.SelectedItem.ToString();
                    if (selectedStatus != "Все")
                    {
                        statusFilter = selectedStatus;
                    }
                }

                string priorityFilter = "";
                if (PriorityFilterCombo.SelectedItem != null)
                {
                    string selectedPriority = PriorityFilterCombo.SelectedItem.ToString();
                    if (selectedPriority != "Все")
                    {
                        priorityFilter = selectedPriority;
                    }
                }

                int assigneeIdFilter = 0;
                Employee selectedEmp = AssigneeFilterCombo.SelectedItem as Employee;
                if (selectedEmp != null)
                {
                    assigneeIdFilter = selectedEmp.Id;
                }

                DateTimeOffset fromDate = DateTimeOffset.MinValue;
                if (FromDatePicker.SelectedDate != null)
                {
                    DateTime d = FromDatePicker.SelectedDate.Value;
                    fromDate = new DateTimeOffset(d, TimeSpan.Zero);
                }

                DateTimeOffset toDate = DateTimeOffset.MaxValue;
                if (ToDatePicker.SelectedDate != null)
                {
                    DateTime d = ToDatePicker.SelectedDate.Value.AddDays(1);
                    toDate = new DateTimeOffset(d, TimeSpan.Zero);
                }

                List<Ticket> tickets = await _ticketRepo.GetAllAsync(statusFilter, priorityFilter, assigneeIdFilter, fromDate, toDate);
                TicketsGrid.ItemsSource = tickets;
                StatusBarText.Text = "Загружено заявок: " + tickets.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки заявок: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void Filter_Changed(object sender, EventArgs e)
        {
            await LoadTicketsAsync();
        }

        private async void ResetFilterButton_Click(object sender, RoutedEventArgs e)
        {
            _isLoaded = false;
            StatusFilterCombo.SelectedIndex = 0;
            PriorityFilterCombo.SelectedIndex = 0;
            AssigneeFilterCombo.SelectedIndex = 0;
            FromDatePicker.SelectedDate = null;
            ToDatePicker.SelectedDate = null;
            _isLoaded = true;

            await LoadTicketsAsync();
        }

        private async void CreateTicketButton_Click(object sender, RoutedEventArgs e)
        {
            CreateTicketWindow window = new CreateTicketWindow(_ticketService, _employeeRepo, _equipmentRepo);
            bool saved = window.ShowDialog() == true;
            if (saved)
            {
                await LoadTicketsAsync();
            }
        }

        private async void AssignButton_Click(object sender, RoutedEventArgs e)
        {
            Ticket selected = TicketsGrid.SelectedItem as Ticket;
            if (selected == null)
            {
                MessageBox.Show("Сначала выберите заявку в таблице.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ActionWindow window = new ActionWindow(_ticketService, _employeeRepo, selected, true);
            bool saved = window.ShowDialog() == true;
            if (saved)
            {
                await LoadTicketsAsync();
            }
        }

        private async void ChangeStatusButton_Click(object sender, RoutedEventArgs e)
        {
            Ticket selected = TicketsGrid.SelectedItem as Ticket;
            if (selected == null)
            {
                MessageBox.Show("Сначала выберите заявку в таблице.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ActionWindow window = new ActionWindow(_ticketService, _employeeRepo, selected, false);
            bool saved = window.ShowDialog() == true;
            if (saved)
            {
                await LoadTicketsAsync();
            }
        }

        private async void StatsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                TicketStatistics stats = await _ticketService.GetStatisticsAsync(DateTimeOffset.UtcNow);
                string message = "Количество заявок по статусам:\n";
                message = message + "- New: " + stats.CountByStatus[Status.New] + "\n";
                message = message + "- InProgress: " + stats.CountByStatus[Status.InProgress] + "\n";
                message = message + "- Resolved: " + stats.CountByStatus[Status.Resolved] + "\n";
                message = message + "- Closed: " + stats.CountByStatus[Status.Closed] + "\n";
                message = message + "- Cancelled: " + stats.CountByStatus[Status.Cancelled] + "\n\n";
                message = message + "Просрочено по SLA: " + stats.OverdueCount + "\n";
                message = message + "Среднее время решения (ч): " + stats.AverageResolutionHours;

                MessageBox.Show(message, "Отчёт и статистика", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка расчёта статистики: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void DeleteEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            Employee selected = AssigneeFilterCombo.SelectedItem as Employee;
            if (selected == null || selected.Id == 0)
            {
                MessageBox.Show("Выберите конкретного сотрудника в фильтре «Исполнитель» сверху, чтобы удалить его.", "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                await _ticketService.SoftDeleteEmployeeAsync(selected.Id);
                MessageBox.Show("Сотрудник успешно удалён (is_deleted = true).", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadEmployeesFilterAsync();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message, "Запрещено правилами", MessageBoxButton.OK, MessageBoxImage.Warning);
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
    }
}
