using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BDWater
{
    public partial class watqualindAdd : Form
    {
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public watqualindAdd()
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

                // Получаем SAMPLE_ID из адреса (ComboBox2)
                int sampleId = GetSampleIdByLocation(districtId);
                if (sampleId == -1)
                {
                    MessageBox.Show("Не удалось найти запись пробы воды для выбранного адреса!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Добавляем запись в базу данных
                AddWaterQualityIndicator(sampleId);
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

            // Проверка выбора адреса
            if (comboBox2.SelectedItem == null || comboBox2.SelectedIndex == 0)
            {
                MessageBox.Show("Выберите адрес!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox2.Focus();
                return false;
            }

            // Проверка числовых полей с безопасным парсингом
            if (!TryParseDecimal(textBox2.Text, out decimal mineralization) || mineralization < 0)
            {
                MessageBox.Show("Введите корректное значение минерализации!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox2.Focus();
                return false;
            }

            if (!TryParseDecimal(textBox3.Text, out decimal conductivity) || conductivity < 0)
            {
                MessageBox.Show("Введите корректное значение электрической проводимости!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox3.Focus();
                return false;
            }

            if (!TryParseDecimal(textBox4.Text, out decimal hardness) || hardness < 0)
            {
                MessageBox.Show("Введите корректное значение жесткости!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox4.Focus();
                return false;
            }

            if (!TryParseDecimal(textBox5.Text, out decimal turbidity) || turbidity < 0)
            {
                MessageBox.Show("Введите корректное значение помутнения!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox5.Focus();
                return false;
            }

            if (!TryParseDecimal(textBox6.Text, out decimal iron) || iron < 0)
            {
                MessageBox.Show("Введите корректное значение железа!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox6.Focus();
                return false;
            }

            if (!TryParseDecimal(textBox7.Text, out decimal phLevel) || phLevel < 0 || phLevel > 14)
            {
                MessageBox.Show("Введите корректное значение pH (0-14)!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox7.Focus();
                return false;
            }

            if (!TryParseDecimal(textBox8.Text, out decimal chlorine) || chlorine < 0)
            {
                MessageBox.Show("Введите корректное значение хлора!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox8.Focus();
                return false;
            }

            if (!TryParseDecimal(textBox9.Text, out decimal nitrates) || nitrates < 0)
            {
                MessageBox.Show("Введите корректное значение нитратов!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox9.Focus();
                return false;
            }

            return true;
        }

        private bool TryParseDecimal(string value, out decimal result)
        {
            result = 0;

            if (string.IsNullOrWhiteSpace(value))
                return false;

            // Пробуем парсить с учетом текущей культуры (где разделитель - запятая)
            if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out result))
                return true;

            // Если не получилось, пробуем с инвариантной культурой (где разделитель - точка)
            if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out result))
                return true;

            return false;
        }


        private int GetSelectedDistrictId()
        {
            if (comboBox1.SelectedItem is DistrictItem districtItem && comboBox1.SelectedIndex > 0)
            {
                return districtItem.Id;
            }
            return -1;
        }

        // Измененный метод - принимает districtId как параметр
        private int GetSampleIdByLocation(int districtId)
        {
            string selectedLocation = comboBox2.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(selectedLocation) || selectedLocation == "-- Выберите местоположение --")
                return -1;

            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                string query = @"SELECT SAMPLE_ID 
                       FROM WATER_SAMPLES 
                       WHERE LOCATION_DESCRIPTION = @LocationDescription 
                       AND DISTRICT_ID = @DistrictId";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@LocationDescription", selectedLocation);
                    command.Parameters.AddWithValue("@DistrictId", districtId); // Используем переданный districtId

                    object result = command.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : -1;
                }
            }
        }

        private void AddWaterQualityIndicator(int sampleId)
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                string query = @"
INSERT INTO WATER_QUALITY_INDICATORS (
    SAMPLE_ID,
    MINERALIZATION,
    ELECTRICAL_CONDUCTIVITY,
    HARDNESS,
    TURBIDITY,
    IRON,
    PH_LEVEL,
    CHLORINE,
    NITRATES
) VALUES (
    @SampleId,
    @Mineralization,
    @ElectricalConductivity,
    @Hardness,
    @Turbidity,
    @Iron,
    @PhLevel,
    @Chlorine,
    @Nitrates
)";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    // Правильно преобразуем все значения с учетом десятичных разделителей
                    command.Parameters.AddWithValue("@SampleId", sampleId);
                    command.Parameters.AddWithValue("@Mineralization", SafeParseDecimalForDb(textBox2.Text));
                    command.Parameters.AddWithValue("@ElectricalConductivity", SafeParseDecimalForDb(textBox3.Text));
                    command.Parameters.AddWithValue("@Hardness", SafeParseDecimalForDb(textBox4.Text));
                    command.Parameters.AddWithValue("@Turbidity", SafeParseDecimalForDb(textBox5.Text));
                    command.Parameters.AddWithValue("@Iron", SafeParseDecimalForDb(textBox6.Text));
                    command.Parameters.AddWithValue("@PhLevel", SafeParseDecimalForDb(textBox7.Text));
                    command.Parameters.AddWithValue("@Chlorine", SafeParseDecimalForDb(textBox8.Text));
                    command.Parameters.AddWithValue("@Nitrates", SafeParseDecimalForDb(textBox9.Text));

                    int rowsAffected = command.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show("Показатели качества воды успешно добавлены!", "Успех",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                        ClearForm();
                    }
                    else
                    {
                        MessageBox.Show("Не удалось добавить показатели качества воды!", "Ошибка",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }


        // Безопасный метод для парсинга decimal
        private decimal SafeParseDecimalForDb(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0;

            // Заменяем запятую на точку для корректной работы с SQL
            string normalizedValue = value.Replace(",", ".");

            if (decimal.TryParse(normalizedValue, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal result))
                return result;

            return 0;
        }

        // Метод для получения decimal значения из текстового поля
        private decimal GetDecimalFromTextBox(TextBox textBox)
        {
            return SafeParseDecimalForDb(textBox.Text);
        }

        private void ClearForm()
        {
            // Сбрасываем комбобоксы к значениям по умолчанию
            if (comboBox1.Items.Count > 0)
                comboBox1.SelectedIndex = 0;

            if (comboBox2.Items.Count > 0)
                comboBox2.SelectedIndex = 0;

            // Очищаем текстовые поля
            textBox2.Text = "";
            textBox3.Text = "";
            textBox4.Text = "";
            textBox5.Text = "";
            textBox6.Text = "";
            textBox7.Text = "";
            textBox8.Text = "";
            textBox9.Text = "";

            // Устанавливаем фокус на первый элемент
            comboBox1.Focus();
        }

        private void watqualindAdd_Load(object sender, EventArgs e)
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

        private void comboBox1_SelectedIndexChanged_1(object sender, EventArgs e)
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
