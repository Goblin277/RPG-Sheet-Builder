<template>
  <div>
    <NavigationBar />
    <div class="profile-container">
      <div class="profile-header">
        <h1>Профиль пользователя</h1>
      </div>
      
      <div class="profile-content">
        <div class="profile-info">
          <div class="info-item">
            <label>Логин:</label>
            <span class="info-value">{{ username }}</span>
          </div>
          
          <div class="info-item">
            <label>e-mail:</label>
            <span class="info-value">{{ email }}</span>
          </div>
        </div>
        
        <div class="profile-actions">
          <button class="edit-profile-btn" @click="showEditModal = true">Редактировать профиль</button>
          <button class="logout-btn" @click="logout">Выйти</button>
        </div>
      </div>

      <div v-if="showEditModal" class="modal-overlay" @click="showEditModal = false">
        <div class="modal-content" @click.stop>
          <button class="close-btn" @click="showEditModal = false">×</button>
          <h2>Редактирование профиля</h2>
          <form @submit.prevent="saveProfile">
            <div class="form-group">
              <label>Логин:</label>
              <input 
                v-model="editData.username" 
                placeholder="Введите новый логин"
                class="edit-input"
              />
            </div>

            <div class="form-group">
              <label>Текущий пароль:</label>
              <input 
                v-model="editData.currentPassword" 
                type="password" 
                placeholder="Введите текущий пароль"
                class="edit-input"
              />
            </div>

            <div class="form-group">
              <label>Новый пароль:</label>
              <input 
                v-model="editData.newPassword" 
                type="password" 
                placeholder="Введите новый пароль"
                class="edit-input"
              />
            </div>

            <div class="form-group">
              <label>Повторите новый пароль:</label>
              <input 
                v-model="editData.confirmPassword" 
                type="password" 
                placeholder="Повторите новый пароль"
                class="edit-input"
              />
            </div>

            <div class="form-actions">
              <button type="submit" class="btn-primary">Сохранить изменения</button>
              <button type="button" class="btn-secondary" @click="showEditModal = false">Отмена</button>
            </div>
            
            <p v-if="editError" class="error">{{ editError }}</p>
            <p v-if="editSuccess" class="success">{{ editSuccess }}</p>
          </form>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive } from 'vue';
import { useAuthStore } from '../stores/authStore';
import { useRouter } from 'vue-router';
import NavigationBar from '../components/NavigationBar.vue';
import api from '../services/api';

const auth = useAuthStore();
const router = useRouter();

const email = ref(auth.user?.email ?? 'User@gmail.com');
const username = ref(auth.user?.username ?? 'Пользователь');
const password = ref('qwertql2345');

const showPassword = ref(false);
const showEditModal = ref(false);

const editData = reactive({
  username: '',
  currentPassword: '',
  newPassword: '',
  confirmPassword: ''
});

const editError = ref('');
const editSuccess = ref('');

const togglePasswordVisibility = () => {
  showPassword.value = !showPassword.value;
};

const saveProfile = async () => {
  editError.value = '';
  editSuccess.value = '';

  const hasUsernameChanges = editData.username && editData.username !== username.value;
  const hasPasswordChanges = editData.newPassword && editData.currentPassword;

  if (!hasUsernameChanges && !hasPasswordChanges) {
    editError.value = 'Нет изменений для сохранения';
    return;
  }

  if (hasPasswordChanges) {
    if (editData.newPassword !== editData.confirmPassword) {
      editError.value = 'Новые пароли не совпадают';
      return;
    }

    if (editData.newPassword.length < 6) {
      editError.value = 'Пароль должен содержать минимум 6 символов';
      return;
    }
  }

  try {
    if (hasUsernameChanges) {
      await api.put('/Account/update-username', {
        newUsername: editData.username
      });
      username.value = editData.username;
      auth.setUser(email.value, username.value);
    }

    if (hasPasswordChanges) {
      await api.put('/Account/change-password', {
        currentPassword: editData.currentPassword,
        newPassword: editData.newPassword
      });
      password.value = editData.newPassword;
    }

    editSuccess.value = 'Профиль успешно обновлен!';
    
    setTimeout(() => {
      showEditModal.value = false;
      editSuccess.value = '';
      Object.assign(editData, {
        username: '',
        currentPassword: '',
        newPassword: '',
        confirmPassword: ''
      });
    }, 2000);

  } catch (err: any) {
    editError.value = err.response?.data || 'Ошибка при сохранении изменений';
  }
};

const openEditModal = () => {
  editData.username = username.value;
  showEditModal.value = true;
};

const logout = () => {
  auth.logout();
  router.push('/');
};
</script>

<style scoped>
.profile-container {
  min-height: 100vh;
  background-color: #F8F4E9;
  padding: 20px;
  font-family: 'Kelly Slab', cursive;
  margin: 0;
  width: 100%;
}

.profile-header {
  text-align: center;
  margin-bottom: 3rem;
  color: #2C1810;
}

.profile-header h1 {
  font-size: 2.5rem;
  margin: 0;
  font-weight: normal;
}

.profile-content {
  max-width: 600px;
  margin: 0 auto;
  background: white;
  border-radius: 15px;
  padding: 2rem;
  box-shadow: 0 4px 6px rgba(0, 0, 0, 0.1);
}

.profile-info {
  margin-bottom: 2rem;
}

.info-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 1rem 0;
  border-bottom: 1px solid #E6DFCC;
  gap: 1rem;
}

.info-item:last-child {
  border-bottom: none;
}

.info-item label {
  font-weight: bold;
  color: #2C1810;
  font-size: 1.1rem;
  min-width: 120px;
}

.info-value {
  color: #8B4513;
  font-size: 1.1rem;
  flex: 1;
}

.view-btn {
  background: none;
  border: 1px solid #8B4513;
  color: #8B4513;
  padding: 6px 10px;
  border-radius: 4px;
  cursor: pointer;
  font-size: 0.9rem;
  transition: all 0.3s;
  min-width: 40px;
}

.view-btn:hover {
  background: #8B4513;
  color: white;
}

.profile-actions {
  display: flex;
  gap: 1rem;
  justify-content: center;
  flex-wrap: wrap;
  margin-top: 2rem;
}

.edit-profile-btn {
  background: #8B4513;
  color: white;
  font-family: 'Kelly Slab';
  border: none;
  padding: 12px 24px;
  border-radius: 6px;
  cursor: pointer;
  font-size: 1rem;
  transition: background 0.3s;
  min-width: 200px;
}

.edit-profile-btn:hover {
  background: #A0522D;
}

.logout-btn {
  background: #8B4513;
  color: white;
  font-family: 'Kelly Slab';
  border: none;
  padding: 12px 24px;
  border-radius: 6px;
  cursor: pointer;
  font-size: 1rem;
  transition: background 0.3s;
  min-width: 150px;
}

.logout-btn:hover {
  background: #8B4513;
}

.modal-overlay {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
}

.modal-content {
  background: white;
  padding: 2rem;
  border-radius: 10px;
  width: 90%;
  max-width: 500px;
  position: relative;
  color: #333;
}

.close-btn {
  position: absolute;
  top: 10px;
  right: 15px;
  background: none;
  border: none;
  font-size: 1.5rem;
  cursor: pointer;
  color: #8B4513;
}

.modal-content h2 {
  margin-bottom: 1.5rem;
  text-align: center;
  color: #2C1810;
}

.modal-content form {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.form-group label {
  font-weight: bold;
  color: #2C1810;
  font-size: 1rem;
}

.edit-input {
  padding: 12px;
  border: 1px solid #ddd;
  border-radius: 6px;
  font-size: 1rem;
  font-family: 'Kelly Slab';
  transition: border-color 0.3s;
}

.edit-input:focus {
  border-color: #8B4513;
  outline: none;
}

.form-actions {
  display: flex;
  gap: 1rem;
  justify-content: center;
  margin-top: 1rem;
}

.btn-primary {
  background: #8B4513;
  color: white;
  font-family: 'Kelly Slab';
  border: none;
  padding: 12px 24px;
  border-radius: 6px;
  cursor: pointer;
  font-size: 1rem;
  transition: background 0.3s;
  min-width: 200px;
}

.btn-primary:hover {
  background: #A0522D;
}

.btn-secondary {
  background: #6c757d;
  color: white;
  font-family: 'Kelly Slab';
  border: none;
  padding: 12px 24px;
  border-radius: 6px;
  cursor: pointer;
  font-size: 1rem;
  transition: background 0.3s;
  min-width: 100px;
}

.btn-secondary:hover {
  background: #545b62;
}

.error {
  color: #8B4513;
  text-align: center;
  margin-top: 1rem;
  font-size: 0.9rem;
}

.success {
  color: #8B4513;
  text-align: center;
  margin-top: 1rem;
  font-size: 0.9rem;
}

@media (max-width: 768px) {
  .profile-container {
    padding: 10px;
  }
  
  .profile-header h1 {
    font-size: 2rem;
  }
  
  .profile-content {
    padding: 1.5rem;
    margin: 0 10px;
  }
  
  .info-item {
    flex-direction: column;
    align-items: flex-start;
    gap: 0.5rem;
  }
  
  .profile-actions {
    flex-direction: column;
    align-items: center;
  }
  
  .edit-profile-btn,
  .logout-btn {
    width: 100%;
    max-width: 250px;
  }
  
  .form-actions {
    flex-direction: column;
  }
  
  .btn-primary,
  .btn-secondary {
    width: 100%;
  }
}
</style>