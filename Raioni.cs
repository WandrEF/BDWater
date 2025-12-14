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
    public partial class Raioni : Form
    {
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public Raioni()
        {
            InitializeComponent();
        }

        private void Raioni_Load(object sender, EventArgs e)
        {
            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
SELECT 
    DISTRICT_ID as DistrictID,
    DISTRICT_NAME as DistrictName,
    WATER_INTAKE as WaterIntake
FROM DISTRICTS 
ORDER BY DISTRICT_NAME";

                    using (FbCommand command = new FbCommand(query, connection))
                    {
                        using (FbDataAdapter adapter = new FbDataAdapter(command))
                        {
                            DataTable dataTable = new DataTable();
                            adapter.Fill(dataTable);

                            // Очистка существующих строк
                            dataGridView1.Rows.Clear();

                            foreach (DataRow row in dataTable.Rows)
                            {
                                int rowIndex = dataGridView1.Rows.Add();
                                dataGridView1.Rows[rowIndex].Cells["Column1"].Value = row["DistrictID"];        // ID района
                                dataGridView1.Rows[rowIndex].Cells["Column2"].Value = row["DistrictName"];     // Название района
                                dataGridView1.Rows[rowIndex].Cells["Column3"].Value = row["WaterIntake"];      // Водозабор
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            AddDist ad = new AddDist();
            ad.ShowDialog(this);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                // Проверяем, что есть выделенная строка в DataGridView
                if (dataGridView1.CurrentRow == null || dataGridView1.CurrentRow.IsNewRow)
                {
                    MessageBox.Show("Выберите запись для редактирования!", "Информация",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Получаем ID записи из выделенной строки
                if (dataGridView1.CurrentRow.Cells["Column1"].Value == null)
                {
                    MessageBox.Show("Не удалось получить ID записи!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                int districtId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["Column1"].Value);
                string districtName = dataGridView1.CurrentRow.Cells["Column2"].Value?.ToString() ?? "";
                string waterIntake = dataGridView1.CurrentRow.Cells["Column3"].Value?.ToString() ?? "";

                // Создаем и показываем форму редактирования
                EditDist ed = new EditDist();

                // Передаем данные в форму редактирования
                ed.SetDistrictData(districtId, districtName, waterIntake);

                // Показываем форму как диалог
                DialogResult result = ed.ShowDialog(this);

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии формы редактирования: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
