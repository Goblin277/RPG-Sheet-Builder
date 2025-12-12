<template>
  <div class="home">
    <div class="hero-section">
      <div class="logo-container">
        <img src="../assets/logo.svg" alt="Логотип приложения" class="logo" style="height: 250px;">
      </div>
      <h1>Создай лист персонажа под любую ролевую систему!</h1>
      <p class="subtitle">Чтобы продолжить, войдите в свой аккаунт или создайте новый</p>
      
      <div class="features">
        <ul>
          <li>
            📚 Поддержка любых систем
          </li>
          <li>
            🎨 Создание листов под ваши нужды
          </li>
          <li>
            🔒 Безопасное хранилище для персонажей
          </li>
        </ul>
      </div>
      
      <div class="auth-buttons">
        <button @click="showRegisterModal = true" class="btn-primary">Зарегистрироваться</button>
        <button @click="showLoginModal = true" class="btn-secondary">Войти в аккаунт</button>
      </div>
    </div>

    <div v-if="showRegisterModal" class="modal-overlay" @click="showRegisterModal = false">
      <div class="modal-content" @click.stop>
        <button class="close-btn" @click="showRegisterModal = false">×</button>
        <h2>Регистрация</h2>
        <form @submit.prevent="register">
          <input v-model="registerData.username" placeholder="Имя пользователя" required />
          <input v-model="registerData.email" type="email" placeholder="Email" required />
          <input v-model="registerData.password" type="password" placeholder="Пароль" required />
          <button type="submit" class="btn-primary">Зарегистрироваться</button>
          <p v-if="registerError" class="error">{{ registerError }}</p>
        </form>
      </div>
    </div>

    <div v-if="showLoginModal" class="modal-overlay" @click="showLoginModal = false">
      <div class="modal-content" @click.stop>
        <button class="close-btn" @click="showLoginModal = false">×</button>
        <h2>Вход</h2>
        <form @submit.prevent="login">
          <input v-model="loginData.email" type="email" placeholder="Email" required />
          <input v-model="loginData.password" type="password" placeholder="Пароль" required />
          <button type="submit" class="btn-primary">Войти</button>
          <p v-if="loginError" class="error">{{ loginError }}</p>
        </form>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { useAuthStore } from '../stores/authStore';
import { useRouter } from 'vue-router';
import api from '../services/api';

const auth = useAuthStore();
const router = useRouter();

const showRegisterModal = ref(false);
const showLoginModal = ref(false);

const registerData = reactive({
  username: '',
  email: '',
  password: ''
});

const loginData = reactive({
  email: '',
  password: ''
});

const registerError = ref('');
const loginError = ref('');

const register = async () => {
  if (registerData.password.trim().length < 6) {
    registerError.value = 'Пароль должен содержать минимум 6 символов';
    return;
  }

  try {
    await api.post('/Account/register', {
      username: registerData.username,
      email: registerData.email,
      password: registerData.password
    });
    
    const loginRes = await api.post('/Account/login', {
      email: registerData.email,
      password: registerData.password
    });

    auth.setToken(loginRes.data.token);
    auth.setUser(loginRes.data.email ?? registerData.email, loginRes.data.username ?? registerData.username);

    registerError.value = '';
    showRegisterModal.value = false;
    
    Object.assign(registerData, { username: '', email: '', password: '' });
    
    router.push('/profile');
  } catch (err: any) {
    registerError.value = err.response?.data || 'Ошибка регистрации';
  }
};

const login = async () => {
  try {
    const res = await api.post('/Account/login', {
      email: loginData.email,
      password: loginData.password
    });

    auth.setToken(res.data.token);
    auth.setUser(res.data.email ?? 'Неизвестно', res.data.username ?? res.data.Username ?? 'Неизвестно');

    loginError.value = '';
    showLoginModal.value = false;
    
    Object.assign(loginData, { email: '', password: '' });
    
    router.push('/profile');
  } catch (err: any) {
    loginError.value = err.response?.data || 'Ошибка входа';
  }
};

onMounted(() => {
  if (auth.token) {
    router.push('/profile');
  }
});
</script>

<style scoped>
.home {
  min-height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  background-color: #E6DFCC;
  padding: 20px;
  font-family: 'Kelly Slab', cursive;
  margin: 0;
  width: 100%; 
}

.hero-section {
  text-align: center;
  color: #2C1810;
  max-width: 800px;
  width: 100%;
}

h1 {
  font-size: 2.5rem;
  margin-bottom: 1rem;
}

.subtitle {
  font-size: 1.2rem;
  margin-bottom: 3rem;
  opacity: 0.9;
}

.features {
  display: flex;
  justify-content: center;
  gap: 2rem;
  margin-bottom: 3rem;
  flex-wrap: wrap;
}

.auth-buttons {
  display: flex;
  gap: 1rem;
  justify-content: center;
  flex-wrap: wrap;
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
}

.btn-primary:hover {
  background: #8B4513;
}

.btn-secondary {
  background: #8B4513;
  color: white;
  font-family: 'Kelly Slab';
  border: none;
  padding: 12px 24px;
  border-radius: 6px;
  cursor: pointer;
  font-size: 1rem;
  transition: background 0.3s;
}

.btn-secondary:hover {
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
  max-width: 400px;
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
}

.modal-content form {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.modal-content input {
  padding: 12px;
  border: 1px solid #ddd;
  border-radius: 6px;
  font-size: 1rem;
}

.error {
  color: #f44336;
  text-align: center;
  margin-top: 1rem;
}

@media (max-width: 768px) {
  h1 {
    font-size: 2rem;
  }
  
  .features {
    flex-direction: column;
    align-items: center;
  }
  
  .auth-buttons {
    flex-direction: column;
    align-items: center;
  }
  
  .auth-buttons button {
    width: 100%;
    max-width: 250px;
  }
}
</style>