<template>
  <nav class="navbar">
    <div class="nav-left">
      <button 
        @click="navigateTo('/template-creator')" 
        :class="['nav-btn', { 'active': $route.path === '/template-creator' }]"
      >
        Создание шаблона
      </button>
      <button 
        @click="navigateTo('/character-creator')" 
        :class="['nav-btn', { 'active': $route.path === '/character-creator' }]"
      >
        Создание персонажа
      </button>
    </div>
    <div class="nav-right">
      <button 
        @click="navigateTo('/profile')" 
        :class="['nav-btn', { 'active': $route.path === '/profile' }]"
      >
        Профиль
      </button>
    </div>
  </nav>
</template>

<script setup lang="ts">
import { useRouter } from 'vue-router';

const router = useRouter();

const navigateTo = (path: string) => {
  router.push(path);
};
</script>

<style scoped>
.navbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 1rem 2rem;
  background-color: #F8F4E9;
  color: white;
  font-family: 'Kelly Slab', cursive;
  position: sticky;
  top: 0;
  z-index: 1000;
}

.nav-left {
  display: flex;
  gap: 1rem;
}

.nav-right {
  display: flex;
  gap: 1rem;
}

.nav-btn {
  background: #5D4037;
  color: white;
  font-family: 'Kelly Slab';
  border: 2px solid #5D4037;
  padding: 10px 20px;
  border-radius: 6px;
  cursor: pointer;
  font-size: 1rem;
  transition: all 0.3s ease;
}

.nav-btn:hover {
  background: #5D4037;
}

.nav-btn.active {
  background: rgba(255, 255, 255, 0.3);
  cursor: default;
  color: #5D4037;
}

@media (max-width: 768px) {
  .navbar {
    padding: 1rem;
    flex-direction: column;
    gap: 1rem;
  }
  
  .nav-left, .nav-right {
    width: 100%;
    justify-content: center;
  }
  
  .nav-btn {
    padding: 8px 16px;
    font-size: 0.9rem;
  }
}
</style>