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
    public partial class EditDist : Form
    {
        private int currentDistrictId;
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public EditDist()
        {
            InitializeComponent();
        }

        // Метод для установки данных района
        public void SetDistrictData(int districtId, string districtName, string waterIntake)
        {
            currentDistrictId = districtId;
            textBox1.Text = districtName;
            textBox2.Text = waterIntake;

            // Опционально: устанавливаем заголовок формы с ID
            this.Text = $"Редактирование района (ID: {districtId})";
        }

        // Кнопка сохранения изменений
        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // Проверка заполнения полей
                if (string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    MessageBox.Show("Введите название района!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox1.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(textBox2.Text))
                {
                    MessageBox.Show("Введите водозабор!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox2.Focus();
                    return;
                }

                string districtName = textBox1.Text.Trim();
                string waterIntake = textBox2.Text.Trim();

                // Проверка длины строк
                if (districtName.Length > 100)
                {
                    MessageBox.Show("Название района не должно превышать 100 символов!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox1.Focus();
                    return;
                }

                if (waterIntake.Length > 100)
                {
                    MessageBox.Show("Водозабор не должен превышать 100 символов!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox2.Focus();
                    return;
                }

                // Проверяем, изменились ли данные
                if (HasDataChanged(districtName, waterIntake))
                {
                    // Обновляем запись в базе данных
                    UpdateDistrictInDatabase(districtName, waterIntake);
                }
                else
                {
                    MessageBox.Show("Данные не были изменены.", "Информация",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.DialogResult = DialogResult.Cancel;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении изменений: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Проверка, изменились ли данные
        private bool HasDataChanged(string newDistrictName, string newWaterIntake)
        {
            // Сравниваем текущие значения с исходными (можно сохранить исходные значения в переменных)
            // Для простоты всегда возвращаем true, но можно реализовать более сложную логику
            return true;
        }

        // Обновление записи в базе данных
        private void UpdateDistrictInDatabase(string districtName, string waterIntake)
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                // Проверяем, нет ли другого района с таким же названием (кроме текущего)
                if (IsDistrictNameExists(connection, districtName, currentDistrictId))
                {
                    MessageBox.Show("Район с таким названием уже существует!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string query = @"UPDATE DISTRICTS 
                           SET DISTRICT_NAME = @DistrictName, 
                               WATER_INTAKE = @WaterIntake 
                           WHERE DISTRICT_ID = @DistrictId";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@DistrictName", districtName);
                    command.Parameters.AddWithValue("@WaterIntake", waterIntake);
                    command.Parameters.AddWithValue("@DistrictId", currentDistrictId);

                    int rowsAffected = command.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show("Данные района успешно обновлены!", "Успех",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);

                        // Закрываем форму с результатом OK
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Не удалось обновить данные района!", "Ошибка",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // Проверка существования района с таким же названием (исключая текущий)
        private bool IsDistrictNameExists(FbConnection connection, string districtName, int excludeDistrictId)
        {
            string query = "SELECT COUNT(*) FROM DISTRICTS WHERE DISTRICT_NAME = @DistrictName AND DISTRICT_ID != @ExcludeDistrictId";

            using (FbCommand command = new FbCommand(query, connection))
            {
                command.Parameters.AddWithValue("@DistrictName", districtName);
                command.Parameters.AddWithValue("@ExcludeDistrictId", excludeDistrictId);

                int count = Convert.ToInt32(command.ExecuteScalar());
                return count > 0;
            }
        }

        // Кнопка отмены
        private void button2_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        // Обработка нажатия клавиши Enter в текстовых полях
        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                button1_Click(sender, e);
                e.Handled = true;
            }
        }

        private void textBox2_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                button1_Click(sender, e);
                e.Handled = true;
            }
        }
    }
}
