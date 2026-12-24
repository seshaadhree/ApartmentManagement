import { initializeTestEnvironment, assertSucceeds, assertFails } from '@firebase/rules-unit-testing';
import { doc, setDoc, updateDoc, getDoc, getDocs, query, collection, where, writeBatch, serverTimestamp, increment, Timestamp } from 'firebase/firestore';
import { readFileSync } from 'node:fs';
import { randomUUID } from 'node:crypto';
const env = await initializeTestEnvironment({projectId:'demo-mangalram',firestore:{rules:readFileSync('firebase/firestore.rules','utf8')}});
const ids={admin:'admin1',treasurer:'treas1',resident:'resident1',other:'resident2',inactive:'inactive1'};
const phones={admin:'9000000001',treasurer:'9000000002',resident:'9000000003',other:'9000000004',inactive:'9000000005'};
const ctx=(name)=>env.authenticatedContext(ids[name],{email:phones[name]+'@mangalram.example',auth_time:Math.floor(Date.now()/1000)}).firestore();
const admin=ctx('admin'), finance=ctx('treasurer'), resident=ctx('resident'), other=ctx('other'), inactive=ctx('inactive');
const unauth=env.unauthenticatedContext().firestore(), outsider=env.authenticatedContext('outside',{email:'9000000099@mangalram.example',auth_time:Math.floor(Date.now()/1000)}).firestore();
const ref=(db,col,id)=>doc(db,col,id);
const stamp=()=>serverTimestamp();
const makeProfile=(name,role,flatId,active=true)=>({name,role,flatId,active,phone:phones[name],createdAt:Timestamp.now(),createdBy:'bootstrap'});
const month='2026-12', date=month+'-24';
const eventId=()=>randomUUID().replaceAll('-','');
function postBatch(db,uid,kind,id,entry,bumps,extra=null,pickEvent=eventId()){
  const b=writeBatch(db);
  b.set(ref(db,kind,id),{...entry,month,date,createdBy:uid,createdAt:stamp()});
  b.set(ref(db,'summaries',month),{month,lastEvent:pickEvent,...Object.fromEntries(Object.entries(bumps).map(([k,v])=>[k,increment(v)]))},{merge:true});
  b.set(ref(db,'summaryLinks',month),{event:pickEvent,kind,entryId:id});
  if(extra) extra(b);
  return b.commit();
}
const payment={flatId:'A101',amount:150000,method:'Cash',reference:'',note:'',requestId:''};
try{
 await env.clearFirestore();
 await env.withSecurityRulesDisabled(async c=>{
   const db=c.firestore();
   for(const [name,role,flat,active] of [['admin','Admin','',true],['treasurer','Treasurer','',true],['resident','Resident','A101',true],['other','Resident','A102',true],['inactive','Resident','A101',false]]){
     await setDoc(ref(db,'users',ids[name]),makeProfile(name,role,flat,active));
   }
   for(const id of ['A101','A102']) await setDoc(ref(db,'flats',id),{label:id,maintenance:150000,startMonth:month,active:true,createdBy:'bootstrap',createdAt:Timestamp.now()});
 });
 await assertFails(getDoc(ref(unauth,'flats','A101')));
 await assertFails(getDoc(ref(outsider,'flats','A101')));
 await assertFails(getDoc(ref(inactive,'flats','A101')));
 await assertSucceeds(getDoc(ref(resident,'flats','A101')));
 await assertFails(getDoc(ref(resident,'flats','A102')));
 await assertFails(updateDoc(ref(resident,'users',ids.resident),{role:'Admin'}));
 await assertFails(updateDoc(ref(finance,'flats','A101'),{maintenance:100}));
 await assertSucceeds(setDoc(ref(finance,'dues','A101_'+month),{flatId:'A101',month,amount:150000,createdBy:ids.treasurer,createdAt:stamp()}));
 await assertFails(setDoc(ref(finance,'dues','A101_'+month),{flatId:'A101',month,amount:150000,createdBy:ids.treasurer,createdAt:stamp()}));
 await assertSucceeds(getDocs(query(collection(resident,'dues'),where('flatId','==','A101'))));
 await assertFails(getDocs(collection(resident,'dues')));
 await assertFails(setDoc(ref(finance,'payments','orphan'),{...payment,month,date,createdBy:ids.treasurer,createdAt:stamp()}));
 await assertFails(postBatch(resident,ids.resident,'payments','fake',payment,{maintenance:150000,cashIn:150000}));
 await assertFails(postBatch(finance,ids.treasurer,'payments','wrongtotal',payment,{maintenance:100,cashIn:100}));
 await assertSucceeds(postBatch(finance,ids.treasurer,'payments','cash1',payment,{maintenance:150000,cashIn:150000}));
 await assertSucceeds(getDoc(ref(resident,'payments','cash1')));
 await assertFails(getDoc(ref(other,'payments','cash1')));
 await assertFails(getDoc(ref(resident,'summaryLinks',month)));
 await assertSucceeds(getDoc(ref(resident,'summaries',month)));
 await assertFails(updateDoc(ref(finance,'summaries',month),{maintenance:999,cashIn:999}));
 await assertFails(updateDoc(ref(finance,'payments','cash1'),{amount:10}));
 const request={flatId:'A101',amount:150000,date,reference:'ABC1234567',status:'Pending',paymentId:'',reviewedBy:'',createdAt:stamp(),createdBy:ids.resident};
 await assertSucceeds(setDoc(ref(resident,'upiRequests','r1'),request));
 await assertFails(setDoc(ref(other,'upiRequests','r2'),{...request,createdBy:ids.other,createdAt:stamp()}));
 await assertFails(updateDoc(ref(resident,'upiRequests','r1'),{status:'Approved'}));
 const upiId='upi-ABC1234567',upi={...payment,method:'UPI',reference:'ABC1234567',requestId:'r1'};
 await assertFails(postBatch(finance,ids.treasurer,'payments',upiId,upi,{maintenance:150000,bankIn:150000}));
 await assertSucceeds(postBatch(finance,ids.treasurer,'payments',upiId,upi,{maintenance:150000,bankIn:150000},b=>b.update(ref(finance,'upiRequests','r1'),{status:'Approved',paymentId:upiId,reviewedBy:ids.treasurer})));
 await assertFails(postBatch(finance,ids.treasurer,'payments',upiId,{...upi,requestId:''},{maintenance:150000,bankIn:150000}));
 const expense={amount:30000,method:'Bank',category:'Common EB',payee:'',note:'',reference:''};
 await assertSucceeds(postBatch(finance,ids.treasurer,'expenses','eb1',expense,{expenses:30000,bankOut:30000}));
 await assertFails(getDoc(ref(resident,'expenses','eb1')));
 let s=(await assertSucceeds(getDoc(ref(resident,'summaries',month)))).data();
 if(s.maintenance!==300000||s.expenses!==30000||s.cashIn!==150000||s.bankIn!==150000||s.bankOut!==30000)throw Error('Incorrect monthly totals');
 if('reference' in s||'entryId' in s||'flatId' in s)throw Error('Summary leaks individual records');
 await assertSucceeds(updateDoc(ref(admin,'users',ids.resident),{active:false}));
 await assertFails(getDoc(ref(resident,'summaries',month)));
 console.log('PASS: Authentication, role isolation, duplicate dues/UPI, financial atomicity, UPI approval, resident privacy, deactivation.');
}finally{await env.cleanup()}
