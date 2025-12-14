using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BDWater
{
    public partial class wat_samAdd : Form
    {
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public wat_samAdd()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // Проверка заполнения обязательных полей
                if (!ValidateInputs())
                    return;

                // Получаем ID района из ComboBox1
                int districtId = GetSelectedDistrictId();
                if (districtId == -1)
                {
                    MessageBox.Show("Выберите район!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Загружаем изображение (опционально)
                byte[] imageData = LoadImage();
                if (imageData == null)
                {
                    // Пользователь отменил выбор изображения, продолжаем без него
                    if (MessageBox.Show("Продолжить без изображения?", "Подтверждение",
                                      MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
                    {
                        return;
                    }
                }

                // Добавляем запись в базу данных
                AddWaterSample(districtId, imageData);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении данных: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateInputs()
        {
            // Проверка выбора района
            if (comboBox1.SelectedItem == null || comboBox1.SelectedIndex == 0)
            {
                MessageBox.Show("Выберите район!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox1.Focus();
                return false;
            }

            // Проверка ввода адреса
            if (string.IsNullOrWhiteSpace(comboBox2.Text) || comboBox2.Text == "-- Выберите местоположение --")
            {
                MessageBox.Show("Введите адрес!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox2.Focus();
                return false;
            }

            // Проверка длины адреса
            if (comboBox2.Text.Length > 200)
            {
                MessageBox.Show("Адрес не должен превышать 200 символов!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox2.Focus();
                return false;
            }

            // Проверка ввода времени
            if (string.IsNullOrWhiteSpace(textBox1.Text))
            {
                MessageBox.Show("Введите время взятия пробы!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return false;
            }

            // Проверка формата времени
            if (!TimeSpan.TryParse(textBox1.Text, out TimeSpan sampleTime))
            {
                MessageBox.Show("Введите корректное время в формате ЧЧ:мм или ЧЧ:мм:сс!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return false;
            }

            return true;
        }

        private int GetSelectedDistrictId()
        {
            if (comboBox1.SelectedItem is DistrictItem districtItem && comboBox1.SelectedIndex > 0)
            {
                return districtItem.Id;
            }
            return -1;
        }

        private byte[] LoadImage()
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Title = "Выберите изображение пробы воды";
                openFileDialog.Filter = "Изображения (*.jpg; *.jpeg; *.png; *.bmp)|*.jpg; *.jpeg; *.png; *.bmp|Все файлы (*.*)|*.*";
                openFileDialog.FilterIndex = 1;
                openFileDialog.RestoreDirectory = true;

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        // Читаем файл в массив байтов
                        byte[] imageData = File.ReadAllBytes(openFileDialog.FileName);

                        // Проверяем размер файла (например, максимум 10MB)
                        if (imageData.Length > 10 * 1024 * 1024)
                        {
                            MessageBox.Show("Размер изображения не должен превышать 10MB!", "Ошибка",
                                          MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return null;
                        }

                        MessageBox.Show($"Изображение загружено успешно! Размер: {imageData.Length} байт", "Успех",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return imageData;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при загрузке изображения: {ex.Message}", "Ошибка",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return null;
                    }
                }
            }
            return null;
        }

        private void AddWaterSample(int districtId, byte[] imageData)
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                string query;

                if (imageData != null)
                {
                    query = @"INSERT INTO WATER_SAMPLES (
                        DISTRICT_ID,
                        SAMPLE_DATE,
                        SAMPLE_TIME,
                        LOCATION_DESCRIPTION,
                        SAMPLE_IMAGE
                    ) VALUES (
                        @DistrictId,
                        @SampleDate,
                        @SampleTime,
                        @LocationDescription,
                        @SampleImage
                    )";
                }
                else
                {
                    query = @"INSERT INTO WATER_SAMPLES (
                        DISTRICT_ID,
                        SAMPLE_DATE,
                        SAMPLE_TIME,
                        LOCATION_DESCRIPTION
                    ) VALUES (
                        @DistrictId,
                        @SampleDate,
                        @SampleTime,
                        @LocationDescription
                    )";
                }

                using (FbCommand command = new FbCommand(query, connection))
                {
                    // Обязательные параметры
                    command.Parameters.AddWithValue("@DistrictId", districtId);
                    command.Parameters.AddWithValue("@SampleDate", dateTimePicker1.Value.Date);
                    command.Parameters.AddWithValue("@SampleTime", TimeSpan.Parse(textBox1.Text));
                    command.Parameters.AddWithValue("@LocationDescription", comboBox2.Text);

                    // Опциональный параметр изображения
                    if (imageData != null)
                    {
                        command.Parameters.AddWithValue("@SampleImage", imageData);
                    }

                    int rowsAffected = command.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        string message = "Проба воды успешно добавлена!";
                        if (imageData != null)
                        {
                            message += "\nИзображение также сохранено.";
                        }

                        MessageBox.Show(message, "Успех",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                        ClearForm();
                    }
                    else
                    {
                        MessageBox.Show("Не удалось добавить пробу воды!", "Ошибка",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ClearForm()
        {
            // Сбрасываем комбобоксы к значениям по умолчанию
            if (comboBox1.Items.Count > 0)
                comboBox1.SelectedIndex = 0;

            if (comboBox2.Items.Count > 0)
                comboBox2.SelectedIndex = 0;

            // Очищаем текстовое поле времени
            textBox1.Text = "";

            // Устанавливаем текущую дату
            dateTimePicker1.Value = DateTime.Today;

            // Устанавливаем фокус на первый элемент
            comboBox1.Focus();
        }

        private void wat_samAdd_Load(object sender, EventArgs e)
        {
            try
            {
                LoadDistrictsToComboBox();
                LoadLocationDescriptionsToComboBox();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadDistrictsToComboBox()
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                string query = @"SELECT DISTRICT_ID, DISTRICT_NAME 
               FROM DISTRICTS 
               ORDER BY DISTRICT_NAME";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    using (FbDataReader reader = command.ExecuteReader())
                    {
                        // Очищаем комбобокс
                        comboBox1.Items.Clear();

                        // Добавляем пустой элемент
                        comboBox1.Items.Add("-- Выберите район --");

                        while (reader.Read())
                        {
                            // Создаем объект для хранения и ID и названия
                            DistrictItem item = new DistrictItem
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("DISTRICT_ID")),
                                Name = reader.GetString(reader.GetOrdinal("DISTRICT_NAME"))
                            };

                            // Добавляем в комбобокс
                            comboBox1.Items.Add(item);
                        }

                        // Настраиваем отображение
                        comboBox1.DisplayMember = "Name"; // Показываем название
                        comboBox1.ValueMember = "Id";     // Значение - ID

                        // Выбираем первый элемент (пустой)
                        if (comboBox1.Items.Count > 0)
                            comboBox1.SelectedIndex = 0;
                    }
                }
            }
        }

        // Обработчик изменения выбора района


        private void LoadLocationDescriptionsToComboBox(int? districtId = null)
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                string query = @"SELECT DISTINCT LOCATION_DESCRIPTION 
               FROM WATER_SAMPLES 
               WHERE LOCATION_DESCRIPTION IS NOT NULL 
               AND LOCATION_DESCRIPTION != ''";

                // Добавляем фильтр по району если указан
                if (districtId.HasValue)
                {
                    query += " AND DISTRICT_ID = @DistrictId";
                }

                query += " ORDER BY LOCATION_DESCRIPTION";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    if (districtId.HasValue)
                    {
                        command.Parameters.AddWithValue("@DistrictId", districtId.Value);
                    }

                    using (FbDataReader reader = command.ExecuteReader())
                    {
                        comboBox2.Items.Clear();
                        comboBox2.Items.Add("-- Выберите местоположение --");

                        while (reader.Read())
                        {
                            string locationDescription = reader["LOCATION_DESCRIPTION"].ToString();
                            comboBox2.Items.Add(locationDescription);
                        }

                        if (comboBox2.Items.Count > 0)
                            comboBox2.SelectedIndex = 0;
                    }
                }
            }
        }

        // Класс для хранения данных района
        public class DistrictItem
        {
            public int Id { get; set; }
            public string Name { get; set; }

            public override string ToString()
            {
                return Name;
            }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem is DistrictItem selectedDistrict && comboBox1.SelectedIndex > 0)
            {
                // Загружаем местоположения только для выбранного района
                LoadLocationDescriptionsToComboBox(selectedDistrict.Id);
            }
            else
            {
                // Очищаем комбобокс местоположений или загружаем все
                comboBox2.Items.Clear();
                comboBox2.Items.Add("-- Выберите местоположение --");
                comboBox2.SelectedIndex = 0;
            }
        }
    }
}
